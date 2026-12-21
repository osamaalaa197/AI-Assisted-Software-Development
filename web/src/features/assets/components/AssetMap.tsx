// The map of SCR-03 (FR-23–FR-25, NFR-04; task-specs T-13): Leaflet with marker clustering. Markers carry the status
// shape (DD-03), clusters the colour of the worst status inside (DD-05) — both as CSS classes, never `style`
// attributes (CSP `style-src 'self'`, ADR-006). Tiles come from GET /api/config. The popup is a React component
// (AssetPopup) rendered into Leaflet's popup node through a portal. `data-ready="true"` is set on the container once
// the first set of points has been drawn (T-15 measures "map usable" with it).
import { useQuery } from '@tanstack/react-query';
import L from 'leaflet';
import 'leaflet.markercluster';
import 'leaflet.markercluster/dist/MarkerCluster.css';
import 'leaflet/dist/leaflet.css';
import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';
import { formatNumber } from '../../../shared/lib/format';
import type { Lang } from '../../../shared/lib/i18n';
import { CONFIG_KEY, fetchConfig, type MapPoint } from '../api/assets';
import { STATUS_LABEL, type Status } from '../lib/filters';
import { AssetPopup } from './AssetPopup';
import './asset-map.css';

/** Riyadh (prototype) until the first points are drawn and the view is fitted to them (T-13 Q9). */
const START: L.LatLngExpression = [24.71, 46.68];
const START_ZOOM = 11;
const SEVERITY: Status[] = ['GOOD', 'NEEDS_MAINTENANCE', 'OUT_OF_SERVICE'];
const OSM_ATTRIBUTION = '© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a>';

const markerIcons = Object.fromEntries(SEVERITY.map((status) => [
  status,
  L.divIcon({ className: `mk ${STATUS_LABEL[status]}`, html: '<span></span>', iconSize: [28, 28] }),
])) as Record<Status, L.DivIcon>;

type PointMarker = L.Marker & { options: L.MarkerOptions & { pid: number; st: Status } };
const markerOptions = (point: MapPoint, title: string) => ({ icon: markerIcons[point.status], title, pid: point.id, st: point.status });

export type Focus = { id: number; n: number };

export function AssetMap({ points, categoryName, focus }: {
  points: MapPoint[] | undefined;
  categoryName: (id: number) => string;
  /** A row of the results column was chosen: zoom to the marker and open its popup. `n` makes repeats count. */
  focus: Focus | null;
}) {
  const { t, i18n } = useTranslation();
  const lang = i18n.language as Lang;
  const element = useRef<HTMLDivElement>(null);
  const map = useRef<L.Map | null>(null);
  const group = useRef<L.MarkerClusterGroup | null>(null);
  const markers = useRef(new Map<number, PointMarker>());
  const popup = useRef<L.Popup | null>(null);
  const clusterLabel = useRef((n: number) => `${t('assets')}: ${formatNumber(n, lang)}`);
  const [node] = useState(() => document.createElement('div'));
  const [openId, setOpenId] = useState<number | null>(null);
  const config = useQuery({ queryKey: CONFIG_KEY, queryFn: fetchConfig, staleTime: Infinity });

  useEffect(() => {
    clusterLabel.current = (n: number) => `${t('assets')}: ${formatNumber(n, lang)}`;
  });

  useEffect(() => {
    const view = L.map(element.current!, { zoomControl: true, maxZoom: 19 }).setView(START, START_ZOOM);
    const cluster = L.markerClusterGroup({
      showCoverageOnHover: false,
      iconCreateFunction: (c) => {
        const worst = c.getAllChildMarkers().reduce((w, m) => Math.max(w, SEVERITY.indexOf((m as PointMarker).options.st)), 0);
        const n = c.getChildCount();
        const size = n < 10 ? 's1' : n < 50 ? 's2' : 's3';
        const px = n < 10 ? 34 : n < 50 ? 40 : 48;
        const label = clusterLabel.current(n);
        return L.divIcon({
          className: `cl ${STATUS_LABEL[SEVERITY[worst]!]} ${size}`,
          html: `<span aria-hidden="true">${formatNumber(n, i18n.language as Lang)}</span><span class="sr-only">${label}</span>`,
          iconSize: [px, px],
        });
      },
    });
    const card = L.popup({ maxWidth: 260, minWidth: 200 });
    card.setContent(node);
    cluster.on('click', (event: L.LeafletEvent) => {
      const marker = (event as L.LeafletEvent & { layer: PointMarker }).layer;
      setOpenId(marker.options.pid);
      card.setLatLng(marker.getLatLng()).openOn(view);
    });
    view.on('popupclose', () => setOpenId(null));
    view.addLayer(cluster);
    map.current = view;
    group.current = cluster;
    popup.current = card;
    const found = markers.current;
    return () => {
      view.remove();
      map.current = null;
      group.current = null;
      popup.current = null;
      found.clear();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- created once; labels are read through refs
  }, [node]);

  const tileUrl = config.data?.tileUrl;
  useEffect(() => {
    if (!tileUrl || !map.current) return undefined;
    const layer = L.tileLayer(tileUrl, { maxZoom: 19, attribution: OSM_ATTRIBUTION }).addTo(map.current);
    return () => {
      layer.remove();
    };
  }, [tileUrl]);

  // Draw the points. Names of the markers (status + category, T-13 Q8) are rebuilt when the language or the
  // category names change; the view is fitted only when the set of points itself changed.
  const fitted = useRef<MapPoint[] | null>(null);
  useEffect(() => {
    const cluster = group.current;
    if (!cluster || !points) return;
    cluster.clearLayers();
    markers.current.clear();
    const layers = points.map((point) => {
      const marker = L.marker([point.lat, point.lng], markerOptions(point, `${t(STATUS_LABEL[point.status])}, ${categoryName(point.categoryId)}`)) as PointMarker;
      markers.current.set(point.id, marker);
      return marker;
    });
    cluster.addLayers(layers);
    if (fitted.current !== points && points.length) {
      map.current?.fitBounds(cluster.getBounds(), { padding: [30, 30], maxZoom: 15, animate: false });
    }
    fitted.current = points;
    element.current!.dataset.ready = 'true';
  }, [points, categoryName, t, lang]);

  // The open marker is enlarged (ui-spec §4 "selected"): a class on its element, which exists while it is visible.
  useEffect(() => {
    const el = openId === null ? undefined : markers.current.get(openId)?.getElement();
    el?.classList.add('sel');
    return () => el?.classList.remove('sel');
  }, [openId]);

  useEffect(() => {
    const marker = focus ? markers.current.get(focus.id) : undefined;
    if (!marker || !group.current) return;
    group.current.zoomToShowLayer(marker, () => {
      setOpenId(focus!.id);
      popup.current?.setLatLng(marker.getLatLng()).openOn(map.current!);
    });
  }, [focus]);

  return (
    <>
      <div ref={element} className="assets-map" role="region" aria-label={t('map')} />
      {openId !== null ? createPortal(<AssetPopup id={openId} />, node) : null}
    </>
  );
}
