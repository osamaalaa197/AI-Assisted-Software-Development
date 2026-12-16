#!/usr/bin/env python3
"""Build the Kingdom's boundary polygon from the pinned OSM relation (ADR-008 v3.1 §Extraction, task-specs T-02).

Input  data/boundary/osm-307584.json      Overpass result of osm-307584.overpassql, saved unchanged
Output data/boundary/ksa-boundary.geojson  one MultiPolygon, WGS84, coordinates as published (not rounded)
       data/boundary/boundary-source.json  the boundary_source row (name, version, dates, licence, SHA-256)

All member ways of role outer/inner are used, maritime ways included, assembled with shapely polygonize.
No land polygon and no coastline clipping. The build fails if any ring does not close.
  python scripts/data/build-boundary.py
"""
import hashlib
import json
import sys
from pathlib import Path

from shapely import MultiPolygon, Polygon, LineString
from shapely.geometry import mapping
from shapely.ops import polygonize_full, unary_union

ROOT = Path(__file__).resolve().parents[2]
DIR = ROOT / "data" / "boundary"
OSM = DIR / "osm-307584.json"
OUT = DIR / "ksa-boundary.geojson"
SOURCE = DIR / "boundary-source.json"
RELATION_ID = 307584
LICENCE = "ODbL 1.0 — © OpenStreetMap contributors (https://www.openstreetmap.org/copyright)"


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def faces(ways: list[LineString], role: str):
    """Polygons enclosed by the ways of one role; any open ring, dangle or cut edge fails the build."""
    if not ways:
        return Polygon()
    polygons, cuts, dangles, invalid = polygonize_full(unary_union(ways))
    problems = [(name, g) for name, g in (("dangles", dangles), ("cut edges", cuts), ("invalid rings", invalid))
                if not g.is_empty]
    if problems:
        for name, g in problems:
            print(f"FAIL: {role} ways have {name}: {g.wkt[:300]}", file=sys.stderr)
        sys.exit("A ring of the relation does not close; boundary not built (ADR-008 v3.1).")
    return unary_union(list(polygons.geoms))


def main() -> None:
    data = json.loads(OSM.read_text(encoding="utf-8"))
    relation = next(e for e in data["elements"] if e["type"] == "relation" and e["id"] == RELATION_ID)
    ways = {"outer": [], "inner": []}
    for member in relation["members"]:
        if member["type"] == "way" and member["role"] in ways:
            ways[member["role"]].append(LineString([(p["lon"], p["lat"]) for p in member["geometry"]]))

    area = faces(ways["outer"], "outer").difference(faces(ways["inner"], "inner"))
    polygons = [area] if isinstance(area, Polygon) else list(area.geoms)
    if not polygons or any(not isinstance(p, Polygon) for p in polygons):
        sys.exit(f"FAIL: unexpected geometry {area.geom_type}")
    boundary = MultiPolygon(sorted(polygons, key=lambda p: (-p.area, p.bounds)))
    if not boundary.is_valid:
        sys.exit("FAIL: assembled boundary is not a valid MultiPolygon")

    feature = {"type": "Feature",
               "properties": {"source": f"OSM relation {RELATION_ID}", "version": relation["version"],
                              "timestamp": relation["timestamp"], "licence": LICENCE},
               "geometry": mapping(boundary)}
    OUT.write_text(json.dumps({"type": "FeatureCollection", "features": [feature]}, separators=(",", ":")) + "\n",
                   encoding="utf-8", newline="\n")

    source = {
        "name": f"OSM relation {RELATION_ID} (admin_level 2), as published incl. maritime extent",
        "source_version": f"version {relation['version']}, {relation['timestamp']}",
        "extracted_at": data["osm3s"]["timestamp_osm_base"],
        "licence": LICENCE,
        "files_sha256": {OSM.name: sha256(OSM), OUT.name: sha256(OUT)},
    }
    SOURCE.write_text(json.dumps(source, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline="\n")
    print(f"built {OUT.name}: {len(boundary.geoms)} polygon(s), "
          f"{sum(len(p.exterior.coords) + sum(len(i.coords) for i in p.interiors) for p in boundary.geoms)} vertices; "
          f"ways outer={len(ways['outer'])} inner={len(ways['inner'])}")


if __name__ == "__main__":
    main()
