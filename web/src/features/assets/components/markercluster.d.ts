// The slice of leaflet.markercluster 1.5.3 that the map uses (no @types package: one dependency fewer, task-specs T-13).
import 'leaflet';

declare module 'leaflet' {
  interface MarkerClusterGroupOptions {
    showCoverageOnHover?: boolean;
    iconCreateFunction?: (cluster: MarkerCluster) => Icon | DivIcon;
  }
  class MarkerCluster extends Marker {
    getAllChildMarkers(): Marker[];
    getChildCount(): number;
  }
  class MarkerClusterGroup extends FeatureGroup {
    constructor(options?: MarkerClusterGroupOptions);
    addLayers(layers: Layer[]): this;
    getBounds(): LatLngBounds;
    zoomToShowLayer(layer: Layer, callback?: () => void): void;
  }
  function markerClusterGroup(options?: MarkerClusterGroupOptions): MarkerClusterGroup;
}
