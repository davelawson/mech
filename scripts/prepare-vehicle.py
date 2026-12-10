"""Prepare MW5 combat vehicles from external UE Viewer exports and their resolved blueprints (Python 3 + Pillow).

Usage: python3 scripts/prepare-vehicle.py <vehicle>...   # id or name, e.g. scorpion or "LRM Carrier 20"
       python3 scripts/prepare-vehicle.py --all
       python3 scripts/prepare-vehicle.py --all --source /path/to/MW5Mercenaries
The selected vehicles live in Data/vehicle-models.json. The source is the folder holding vehicles.json and the
`Game/` exports written by ~/Models/MW5Mercenaries/extract-vehicles.py. Only the runtime GLBs, their manifests
and the shared baked textures belong in the project.
"""
import argparse
import json
from pathlib import Path
import sys
sys.dont_write_bytecode = True
from prepare_mw5_vehicle import Materials, Source, SOURCE, prepare

parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
parser.add_argument("vehicles", nargs="*", help="vehicle id or name")
parser.add_argument("--all", action="store_true", help="prepare every vehicle in Data/vehicle-models.json")
parser.add_argument("--source", type=Path, default=SOURCE, help="folder with vehicles.json and the Game/ exports")
args = parser.parse_args()
data = json.loads((Path(__file__).resolve().parents[1] / "Data/vehicle-models.json").read_text())
if args.all == bool(args.vehicles):
    parser.error("name one or more vehicles, or pass --all")
selected = data["vehicles"] if args.all else []
for name in args.vehicles:
    entry = next((v for v in data["vehicles"] if name in (v["id"], v["name"]) or name.casefold() == v["name"].casefold()), None)
    if entry is None:
        parser.error("unknown vehicle: " + name)
    selected.append(entry)

source = Source(args.source)
materials = Materials(source)
for entry in selected:
    manifest = prepare(source, materials, entry, data["metres_per_source_metre"])
    size = manifest["size_metres"]
    print(f"{entry['id']:24} {manifest['kind']:8} {manifest['runtime_triangles']:6} triangles  "
          f"{size['length']:.1f} x {size['width']:.1f} x {size['height']:.1f} m  "
          f"{len(manifest['weapons'])} weapons, {sum(len(w['markers']) for w in manifest['weapons'])} markers")
