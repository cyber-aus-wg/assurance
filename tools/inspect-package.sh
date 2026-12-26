#!/usr/bin/env bash
# Inspect a packed CyberAus.Assurance candidate (T026): contents, XML
# documentation, and dependency list. Usage: inspect-package.sh <path.nupkg>
set -euo pipefail

pkg="${1:?usage: inspect-package.sh <path.nupkg>}"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

unzip -q "$pkg" -d "$tmp"
echo "== Package contents =="
find "$tmp" -type f | sed "s|$tmp/||" | sort

echo
echo "== XML documentation =="
doc="$(find "$tmp" -name 'CyberAus.Assurance.xml' | head -1)"
if [ -z "$doc" ]; then
  echo "MISSING: CyberAus.Assurance.xml"
  exit 1
fi
grep -c '<member name=' "$doc" | xargs echo "documented members:"

echo
echo "== Dependencies (nuspec) =="
nuspec="$(find "$tmp" -name '*.nuspec' | head -1)"
python3 - "$nuspec" <<'PY'
import sys, xml.etree.ElementTree as ET
root = ET.parse(sys.argv[1]).getroot()
ns = {"n": "http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"}
deps = root.findall(".//n:dependency", ns)
print("dependency entries:", len(deps))
for d in deps:
    print(f"  {d.get('id')} {d.get('version')}")
PY
