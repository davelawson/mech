"""Prepare MW5 dropships from external UE Viewer exports and their resolved blueprints (Python 3 + Pillow).

Usage: python3 scripts/prepare-dropship.py --all
       python3 scripts/prepare-dropship.py Leopard
       python3 scripts/prepare-dropship.py --all --source /path/to/MW5Mercenaries
The selected dropships live in Data/dropship-models.json; they share the vehicles' scale in Data/vehicle-models.json.
The source is the folder holding dropships.json and the `Game/` exports written by
~/Models/MW5Mercenaries/extract-dropships.py. Only the runtime GLBs, their manifests and baked textures belong in
the project.
"""
import argparse
import json
from pathlib import Path
import sys
sys.dont_write_bytecode = True
from prepare_mw5_dropship import Materials, Source, SOURCE, prepare

parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
parser.add_argument("dropships", nargs="*", help="dropship id or name")
parser.add_argument("--all", action="store_true", help="prepare every dropship in Data/dropship-models.json")
parser.add_argument("--source", type=Path, default=SOURCE, help="folder with dropships.json and the Game/ exports")
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
data = json.loads((root / "Data/dropship-models.json").read_text())
scale = json.loads((root / "Data/vehicle-models.json").read_text())["metres_per_source_metre"]
if args.all == bool(args.dropships):
    parser.error("name one or more dropships, or pass --all")
selected = data["dropships"] if args.all else []
for name in args.dropships:
    entry = next((d for d in data["dropships"] if name.casefold() in (d["id"].casefold(), d["name"].casefold())), None)
    if entry is None:
        parser.error("unknown dropship: " + name)
    selected.append(entry)

source = Source(args.source)
materials = Materials(source)
for entry in selected:
    manifest = prepare(source, materials, entry, scale)
    size = manifest["size_metres"]
    print(f"{entry['id']:12} {manifest['runtime_triangles']:7} triangles ({manifest['unique_triangles']} unique)  "
          f"{size['length']:.1f} x {size['width']:.1f} x {size['height']:.1f} m  "
          f"animations: {', '.join(manifest['animations'])}")
