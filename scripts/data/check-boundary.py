#!/usr/bin/env python3
"""Boundary source check — TC-085, pass rule (a)–(d) of ADR-008 v3.1 §Source check (task-specs T-02 Q6/Q7/Q9).

Compares the built boundary (data/boundary/ksa-boundary.geojson, OSM relation as published) with the
geoBoundaries gbOpen ADM0 files in data/boundary/geoboundaries/. Distances are metres on the ellipsoid:
each measurement is made in an azimuthal-equidistant projection (pyproj, WGS84) centred on the place measured.

  python scripts/data/check-boundary.py            -> run, print, write data/boundary/check-result.json
  python scripts/data/check-boundary.py --verify   -> run, fail if any verdict differs from the committed file (CI)
Exit code 1 when the check fails (or, with --verify, when the committed result is stale).
"""
import hashlib
import json
import sys
from pathlib import Path

from pyproj import Transformer
from shapely import MultiLineString, Point, segmentize, hausdorff_distance
from shapely.geometry import shape
from shapely.ops import linemerge, nearest_points, substring, transform, unary_union

ROOT = Path(__file__).resolve().parents[2]
DIR = ROOT / "data" / "boundary"
GB = DIR / "geoboundaries"
RESULT = DIR / "check-result.json"
EXCEPTIONS = DIR / "check-exceptions.json"

LAND_NEIGHBOURS = ["JOR", "IRQ", "KWT", "QAT", "ARE", "OMN", "YEM"]
WATER_NEIGHBOURS = ["BHR", "EGY"]           # no land border with the Kingdom
BORDER_TOUCH_M = 100                        # Q9: geoBoundaries border = SAU line within 100 m of N's polygon
SEGMENT_REACH_M = 5_000                     # Q9: OSM segment = relation line within 5 km of that border, clipped to its extent (D-44)
DENSIFY_M = 100                             # Q9: both lines densified at 100 m
LAND_BORDER_MAX_M = 1_000                   # rule (a)
AT_SEA_M = 1_000                            # rule (b): "at sea" = more than 1 km from geoBoundaries land
MARITIME_RANGE_M = (12_000, 60_000)         # rule (b)
NEIGHBOUR_OVERLAP_ALLOWED_M = 1_000         # rule (c): overlap allowed only within 1 km of a land border

# (lat, lng) as named in ADR-008 v3.1 and TC-038 (named coordinates only).
MARITIME_FROM = {"Jeddah": (21.4858, 39.1925), "Farasan": (16.7031, 42.1167)}
OFF_JEDDAH = (21.4858, 39.0500)
NARROW_WATERS = {"Haql": ((29.2900, 34.9400), True), "Nuweiba (Egypt)": ((28.9700, 34.6500), False),
                 "Manama": ((26.2285, 50.5860), False)}
TC038_POINTS = {
    "Riyadh": ((24.7136, 46.6753), True), "Jeddah": ((21.4858, 39.1925), True),
    "Dammam": ((26.4207, 50.0888), True), "Farasan island": ((16.7031, 42.1167), True),
    "Red Sea": ((21.0000, 38.5000), False), "Amman": ((31.9539, 35.9106), False),
    "Manama": ((26.2285, 50.5860), False), "Kuwait City": ((29.3759, 47.9774), False),
    "Dubai": ((25.2048, 55.2708), False), "Riyadh swapped": ((46.6753, 24.7136), False),
}


def load(path: Path):
    data = json.loads(path.read_text(encoding="utf-8"))
    return unary_union([shape(f["geometry"]) for f in data["features"]])


def aeqd(lon: float, lat: float):
    """Forward and inverse transforms of an azimuthal-equidistant projection (metres) centred on lon/lat."""
    crs = f"+proj=aeqd +lat_0={lat} +lon_0={lon} +datum=WGS84 +units=m +no_defs"
    fwd = Transformer.from_crs("EPSG:4326", crs, always_xy=True).transform
    inv = Transformer.from_crs(crs, "EPSG:4326", always_xy=True).transform
    return (lambda g: transform(fwd, g)), (lambda g: transform(inv, g))


def covers(area, lat: float, lng: float) -> bool:
    return area.covers(Point(lng, lat))  # planar in lon/lat, like ST_Covers on geometry (ADR-008 v1.1)


def border_lines(ksa, sau, neighbour):
    """Q9: the geoBoundaries border and the matching OSM segment, both in metres around the border's centre."""
    rough = sau.boundary.intersection(neighbour.buffer(0.05))
    if rough.is_empty:
        return None
    c = rough.centroid
    to_m, to_deg = aeqd(c.x, c.y)
    sau_m, n_m = to_m(sau), to_m(neighbour)
    gb_border = sau_m.boundary.intersection(n_m.buffer(BORDER_TOUCH_M))
    if gb_border.is_empty:
        return None
    ring = to_m(ksa).exterior if ksa.geom_type == "Polygon" else to_m(ksa).geoms[0].exterior
    clipped = clip_to_extent(ring, gb_border)
    return gb_border, clipped.intersection(gb_border.buffer(SEGMENT_REACH_M)), to_m, to_deg


def clip_to_extent(ring, gb_border):
    """Q9 as amended (D-44): the OSM segment is clipped to the extent of the geoBoundaries border. For each border
    piece, the relation's line is cut at the points nearest to the piece's two end points and the arc between them
    is kept, so the line is not followed past the border ends (tripoints, coast)."""
    arcs = []
    for piece in getattr(gb_border, "geoms", [gb_border]):
        a, b = sorted((ring.project(Point(piece.coords[0])), ring.project(Point(piece.coords[-1]))))
        arc = substring(ring, a, b)
        if arc.length > ring.length / 2:  # the border is the short way round the ring
            arc = linemerge([substring(ring, b, ring.length), substring(ring, 0, a)])
        arcs.extend(getattr(arc, "geoms", [arc]))
    return MultiLineString([g for g in arcs if g.length > 0])


def rule_a(ksa, sau, gb, items):
    borders = {}
    for iso in LAND_NEIGHBOURS:
        lines = border_lines(ksa, sau, gb[iso])
        if lines is None:
            items.append({"rule": "a", "iso": iso, "item": f"land border {iso}", "pass": False,
                          "detail": "no geoBoundaries border found within 100 m of the neighbour polygon"})
            continue
        gb_border, osm_segment, to_m, to_deg = lines
        borders[iso] = (gb_border, to_m, to_deg)
        if osm_segment.is_empty:
            items.append({"rule": "a", "iso": iso, "item": f"land border {iso}", "pass": False,
                          "detail": "no OSM boundary within 5 km of the geoBoundaries border"})
            continue
        a, b = segmentize(gb_border, DENSIFY_M), segmentize(osm_segment, DENSIFY_M)
        distance = hausdorff_distance(a, b)
        where = worst_place(a, b, to_deg)
        items.append({"rule": "a", "iso": iso, "item": f"land border {iso}", "pass": distance <= LAND_BORDER_MAX_M,
                      "value_m": round(distance), "limit_m": LAND_BORDER_MAX_M,
                      "detail": f"largest distance near lat {where[1]:.4f}, lng {where[0]:.4f}; "
                                f"geoBoundaries border {gb_border.length / 1000:.1f} km, "
                                f"OSM segment {osm_segment.length / 1000:.1f} km"})
    return borders


def worst_place(a, b, to_deg):
    """Where the larger directed distance between the two densified lines is reached (lon, lat)."""
    worst, place = -1.0, None
    for src, dst in ((a, b), (b, a)):
        for x, y in coords(src):
            d = dst.distance(Point(x, y))
            if d > worst:
                worst, place = d, Point(x, y)
    p = to_deg(place)
    return p.x, p.y


def coords(geom):
    if hasattr(geom, "geoms"):
        for g in geom.geoms:
            yield from coords(g)
    else:
        yield from geom.coords


def rule_b(ksa, land, items):
    for name, (lat, lng) in MARITIME_FROM.items():
        to_m, to_deg = aeqd(lng, lat)
        sea_line = to_m(ksa).boundary.difference(to_m(land).buffer(AT_SEA_M))
        if sea_line.is_empty:
            items.append({"rule": "b", "item": f"maritime extent from {name}", "pass": False,
                          "detail": "no part of the relation boundary lies at sea"})
            continue
        origin = Point(0, 0)  # the projection centre is the place itself
        distance = sea_line.distance(origin)
        nearest = to_deg(nearest_points(sea_line, origin)[0])
        low, high = MARITIME_RANGE_M
        items.append({"rule": "b", "item": f"maritime extent from {name}", "pass": low <= distance <= high,
                      "value_m": round(distance), "limit_m": [low, high],
                      "detail": f"nearest boundary point at sea: lat {nearest.y:.4f}, lng {nearest.x:.4f}"})
    lat, lng = OFF_JEDDAH
    items.append({"rule": "b", "item": f"{lat}, {lng} (about 10 km off Jeddah) inside",
                  "pass": covers(ksa, lat, lng)})


def rule_c(ksa, gb, borders, items):
    for iso in LAND_NEIGHBOURS + WATER_NEIGHBOURS:
        neighbour = gb[iso]
        rough = ksa.intersection(neighbour)
        if rough.is_empty or rough.area == 0:
            items.append({"rule": "c", "iso": iso, "item": f"no cover of {iso} land", "pass": True, "value_m": 0})
            continue
        c = rough.centroid
        to_m, to_deg = borders[iso][1:] if iso in borders else aeqd(c.x, c.y)
        overlap = to_m(ksa).intersection(to_m(neighbour))
        if iso in borders:
            overlap = overlap.difference(borders[iso][0].buffer(NEIGHBOUR_OVERLAP_ALLOWED_M))
        overlap = unary_union([g for g in getattr(overlap, "geoms", [overlap]) if g.area > 0])
        if overlap.is_empty:
            items.append({"rule": "c", "iso": iso, "item": f"no cover of {iso} land", "pass": True, "value_m": 0})
            continue
        far = farthest_from(overlap, borders[iso][0]) if iso in borders else None
        centre = to_deg(overlap.centroid)
        items.append({"rule": "c", "iso": iso, "item": f"no cover of {iso} land", "pass": False,
                      "value_m": round(far) if far is not None else None,
                      "detail": f"relation covers {overlap.area / 1e6:.3f} km² of {iso} geoBoundaries land"
                                + (f" beyond 1 km of the land border (up to {far:.0f} m from it)" if far else "")
                                + f"; around lat {centre.y:.4f}, lng {centre.x:.4f}"})
    for name, ((lat, lng), inside) in NARROW_WATERS.items():
        items.append({"rule": "c", "item": f"{name} {'inside' if inside else 'outside'}",
                      "pass": covers(ksa, lat, lng) == inside})


def farthest_from(area, line):
    return max((line.distance(Point(x, y)) for x, y in coords(area.boundary)), default=0.0)


def rule_d(ksa, items):
    for name, ((lat, lng), inside) in TC038_POINTS.items():
        items.append({"rule": "d", "item": f"TC-038 {name} {'inside' if inside else 'outside'}",
                      "pass": covers(ksa, lat, lng) == inside})


def apply_exceptions(ksa, items) -> dict:
    """ADR-008 v3.1 trial-run rule (D-44): a difference that comes only from the second source is recorded, not
    treated as a source fault. For each listed border and rule the measured item is kept as information and the
    border is checked with fixed control points instead (each with its published source)."""
    exceptions = json.loads(EXCEPTIONS.read_text(encoding="utf-8"))
    listed = {(e["iso"], e["rule"]): e for e in exceptions["exceptions"]}
    for item in items:
        e = listed.get((item.get("iso"), item["rule"]))
        if e:
            item["excepted"] = True
            item["detail"] = (item.get("detail", "") + "; " if item.get("detail") else "") + \
                f"measured {'PASS' if item['pass'] else 'FAIL'}; second-source difference recorded: {e['reason']}" + \
                ("; NEW — for BO acceptance" if e.get("bo_acceptance") else "") + "; checked with control points instead"
    for point in exceptions["control_points"]:
        inside = point["inside"]
        items.append({"rule": point["rule"], "iso": point["iso"],
                      "item": f"control point {point['iso']} {point['name']} {'inside' if inside else 'outside'}",
                      "pass": covers(ksa, point["lat"], point["lng"]) == inside,
                      "detail": f"{point['lat']}, {point['lng']} — {point['source']}"})
    return exceptions


def run() -> dict:
    source = json.loads((DIR / "boundary-source.json").read_text(encoding="utf-8"))
    for name, digest in source["files_sha256"].items():
        if hashlib.sha256((DIR / name).read_bytes()).hexdigest() != digest:
            sys.exit(f"FAIL: {name} does not match its SHA-256 in boundary-source.json; rebuild the boundary")
    ksa = load(DIR / "ksa-boundary.geojson")
    gb = {iso: load(GB / f"geoBoundaries-{iso}-ADM0.geojson") for iso in ["SAU"] + LAND_NEIGHBOURS + WATER_NEIGHBOURS}
    land = unary_union(list(gb.values()))

    items: list[dict] = []
    borders = rule_a(ksa, gb["SAU"], gb, items)
    rule_b(ksa, land, items)
    rule_c(ksa, gb, borders, items)
    rule_d(ksa, items)
    exceptions = apply_exceptions(ksa, items)
    failed = [i for i in items if not i["pass"] and not i.get("excepted")]
    return {"check": "TC-085 boundary source check (ADR-008 v3.1, task-specs T-02 Q9 as amended by D-44)",
            "exceptions_status": exceptions["status"],
            "boundary_sha256": source["files_sha256"]["ksa-boundary.geojson"],
            "result": "PASS" if not failed else "FAIL",
            "failed": [f"({i['rule']}) {i['item']}" for i in failed],
            "items": items}


def verdicts(result: dict):
    return (result.get("result"), result.get("boundary_sha256"), result.get("exceptions_status"),
            [(i["rule"], i["item"], i["pass"], i.get("excepted", False)) for i in result.get("items", [])])


def main() -> None:
    result = run()
    for i in result["items"]:
        value = f" {i['value_m']} m" if i.get("value_m") is not None else ""
        state = "EXCEPTED" if i.get("excepted") else ("PASS" if i["pass"] else "FAIL")
        print(f"{state:8}  ({i['rule']}) {i['item']}{value}  {i.get('detail', '')}")
    print(f"TC-085: {result['result']}")
    text = json.dumps(result, indent=2, ensure_ascii=False, default=lambda o: o.item()) + "\n"  # numpy scalars
    if "--verify" in sys.argv:
        # Verdicts only: measured metres and coordinates can differ in the last digit between GEOS/PROJ builds.
        committed = json.loads(RESULT.read_text(encoding="utf-8")) if RESULT.exists() else {}
        if verdicts(committed) != verdicts(json.loads(text)):
            sys.exit("STALE: data/boundary/check-result.json differs from this run; run the check and commit the result")
    else:
        RESULT.write_text(text, encoding="utf-8", newline="\n")
    sys.exit(0 if result["result"] == "PASS" else 1)


if __name__ == "__main__":
    main()
