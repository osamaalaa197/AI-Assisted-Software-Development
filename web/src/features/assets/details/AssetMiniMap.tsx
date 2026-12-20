// The details page's mini map (prototype SCR-05: 240 px, zoom 17, one marker in the status shape). Tiles come from
// GET /api/config (ADR-006); the marker is a CSS-class div icon (CSP style-src 'self'). Informational only: no keyboard
// focus and no pointer editing, so the map carries no controls to name.
import { useQuery } from '@tanstack/react-query';
import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import { useEffect, useRef } from 'react';
import { CONFIG_KEY, fetchConfig } from '../api/assets';
import './details.css';

const DETAIL_ZOOM = 17;
// The same attribution as the location picker (ADR-006: the tile provider is named on every map).
const OSM_ATTRIBUTION = '© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a>';

export function AssetMiniMap({ lat, lng, shape, label }: { lat: number; lng: number; shape: 'GOOD' | 'MAINT' | 'OUT'; label: string }) {
  const config = useQuery({ queryKey: CONFIG_KEY, queryFn: fetchConfig });
  const tileUrl = config.data?.tileUrl;
  const element = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!element.current || !tileUrl) return undefined;
    const map = L.map(element.current, { zoomControl: false, keyboard: false, dragging: true, scrollWheelZoom: false })
      .setView([lat, lng], DETAIL_ZOOM);
    L.tileLayer(tileUrl, { maxZoom: 19, attribution: OSM_ATTRIBUTION }).addTo(map);
    L.marker([lat, lng], {
      keyboard: false,
      interactive: false,
      icon: L.divIcon({ className: `mini-marker ${shape}`, iconSize: [20, 20] }),
    }).addTo(map);
    return () => {
      map.remove();
    };
  }, [tileUrl, lat, lng, shape]);

  // A region, not an image: Leaflet's attribution link is inside it and must stay reachable (axe nested-interactive).
  return <div ref={element} className="mini-map" role="region" aria-label={label} />;
}
