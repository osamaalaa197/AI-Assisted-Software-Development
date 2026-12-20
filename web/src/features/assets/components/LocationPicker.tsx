// SCR-06 / SCR-08 location panel (ui-spec §4 Map picker, §13): a Leaflet map where a tap or click places the marker,
// dragging moves it, and — for the keyboard — Enter on the focused map or the "Place marker at map centre" button
// places it at the centre (RV-AR-03). Each placement asks GET /assets/nearby without `categoryId` whether the point is
// inside the Kingdom and shows the §6 "Outside KSA" text if not; Save stays enabled, the server decides (T-09 Q6, Q7).
// Tiles come from GET /api/config (ADR-006); the marker is a CSS-class div icon (CSP style-src 'self').
import { useQuery } from '@tanstack/react-query';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import { useCallback, useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { errorKey, type ErrorKey } from '../../../shared/api/errors';
import { Icon } from '../../../shared/ui/Icon';
import '../../../shared/ui/button.css';
import { CONFIG_KEY, fetchConfig, fetchInsideKsa, type NearbyItem } from '../api/assets';
import './asset-form.css';

export type Location = { lat: number; lng: number };

/** Riyadh at zoom 6 for a new asset (T-09 Q5); a saved asset opens on its point at street level. */
const START: Location = { lat: 24.7136, lng: 46.6753 };
const START_ZOOM = 6;
const EDIT_ZOOM = 17;

type Props = {
  value: Location | null;
  /** Message from the page (required / server refusal); the "Outside KSA" feedback is added here. */
  error: ErrorKey | undefined;
  onChange: (location: Location) => void;
  /** Same-category assets within 10 m (SCR-08): highlighted on the map as non-interactive markers (T-10, ui-spec §4). */
  nearby?: NearbyItem[] | undefined;
};

export function LocationPicker({ value, error, onChange, nearby }: Props) {
  const { t } = useTranslation();
  const errorId = useId();
  const keysId = useId();
  const container = useRef<HTMLDivElement>(null);
  const map = useRef<L.Map | null>(null);
  const marker = useRef<L.Marker | null>(null);
  const check = useRef(0); // the latest placement wins when answers arrive out of order
  const [outside, setOutside] = useState(false);
  const [checkFailed, setCheckFailed] = useState<ErrorKey | null>(null);
  const config = useQuery({ queryKey: CONFIG_KEY, queryFn: fetchConfig, staleTime: Infinity });
  const initial = useRef(value);
  const changed = useRef(onChange);
  const label = useRef(t('location'));
  useEffect(() => {
    changed.current = onChange;
    label.current = t('location');
    marker.current?.getElement()?.setAttribute('aria-label', label.current);
  });

  /** A point was chosen (tap, drag end, Enter or the centre button): tell the form and ask the boundary. */
  const commit = useCallback((point: L.LatLng) => {
    const location = { lat: point.lat, lng: point.lng };
    changed.current(location);
    const mine = ++check.current;
    fetchInsideKsa(location.lat, location.lng).then(
      (answer) => {
        if (mine !== check.current) return;
        setOutside(!answer.insideKsa);
        setCheckFailed(null);
      },
      (reason: unknown) => {
        if (mine !== check.current) return;
        setOutside(false);
        setCheckFailed(errorKey(reason)); // the check could not run: say why, the server still decides on save
      },
    );
  }, []);

  const putMarker = useCallback((point: L.LatLng) => {
    if (!marker.current) {
      marker.current = L.marker(point, { draggable: true, keyboard: true, icon: L.divIcon({ className: 'pick-marker', iconSize: [24, 24] }) })
        .addTo(map.current!);
      marker.current.getElement()?.setAttribute('aria-label', label.current); // a name for the button role (axe aria-command-name)
      marker.current.on('dragend', () => commit(marker.current!.getLatLng()));
    } else {
      marker.current.setLatLng(point);
    }
  }, [commit]);

  const place = useCallback((point: L.LatLng) => {
    putMarker(point);
    commit(point);
  }, [putMarker, commit]);

  useEffect(() => {
    const element = container.current!;
    const start = initial.current;
    const view = L.map(element, { zoomControl: true }).setView(start ?? START, start ? EDIT_ZOOM : START_ZOOM);
    map.current = view;
    if (start) putMarker(L.latLng(start.lat, start.lng)); // a saved point is not re-checked
    view.on('click', (event: L.LeafletMouseEvent) => place(event.latlng));
    const onKey = (event: KeyboardEvent) => {
      if (event.key !== 'Enter' || event.target !== element) return;
      event.preventDefault();
      place(view.getCenter());
    };
    element.addEventListener('keydown', onKey);
    return () => {
      element.removeEventListener('keydown', onKey);
      view.remove();
      map.current = null;
      marker.current = null;
    };
  }, [place, putMarker]);

  const tileUrl = config.data?.tileUrl;
  useEffect(() => {
    if (!tileUrl || !map.current) return undefined;
    const layer = L.tileLayer(tileUrl, { maxZoom: 19, attribution: '© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a>' }).addTo(map.current);
    return () => {
      layer.remove();
    };
  }, [tileUrl]);

  // Same-category neighbours (SCR-08): static markers, pulsing only when the user has not asked for reduced motion
  // (ui-spec §4, T-10 Q9). Non-interactive, so they take no focus and need no name of their own.
  const highlights = useRef<L.LayerGroup | null>(null);
  useEffect(() => {
    const view = map.current;
    if (!view) return undefined;
    highlights.current?.remove();
    const group = L.layerGroup();
    const reduced = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false;
    for (const item of nearby ?? []) {
      L.marker([Number(item.lat), Number(item.lng)], {
        interactive: false,
        keyboard: false,
        icon: L.divIcon({ className: reduced ? 'near-marker' : 'near-marker pulse', iconSize: [28, 28] }),
      }).addTo(group);
    }
    group.addTo(view);
    highlights.current = group;
    return () => {
      group.remove();
    };
  }, [nearby]);

  const shown: ErrorKey | undefined = error ?? (outside ? 'errors.OUTSIDE_KSA' : (checkFailed ?? undefined));

  return (
    <>
      <span className="lbl">
        {t('location')}
        <span className="req" aria-hidden="true">*</span>
      </span>
      <div className="map-hint">
        <div id="pickmap" ref={container} tabIndex={0} aria-label={t('tapMap')} aria-describedby={[keysId, shown ? errorId : ''].filter(Boolean).join(' ')}
          aria-invalid={shown ? true : undefined} />
        {value ? null : <div className="hint"><Icon name="pin" />{t('tapMap')}</div>}
      </div>
      <div className="help" id={keysId}>{t('mapKeys')}</div>
      <div className="loc-row">
        <button type="button" className="btn sm" onClick={() => map.current && place(map.current.getCenter())}>
          <Icon name="pin" />
          {t('placeCenter')}
        </button>
        <span className="coords num-t" dir="ltr">{value ? `${value.lat.toFixed(6)}, ${value.lng.toFixed(6)}` : ''}</span>
      </div>
      <div className="err" id={errorId} role={shown ? 'alert' : undefined}>
        {shown ? (<><Icon name="alert" />{t(shown)}</>) : null}
      </div>
    </>
  );
}
