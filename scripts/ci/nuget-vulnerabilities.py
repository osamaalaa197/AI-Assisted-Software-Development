#!/usr/bin/env python3
"""NuGet vulnerability gate (ADR-011, TC-079 part): exit 1 on any High or Critical advisory.

  dotnet list GeoAssets.sln package --vulnerable --include-transitive --format json > vulnerable.json
  python3 scripts/ci/nuget-vulnerabilities.py vulnerable.json
Lower severities are printed but do not fail the build."""
import json, sys

FAIL = {'high', 'critical'}

def findings(report):
    for project in report.get('projects', []):
        for framework in project.get('frameworks', []):
            for kind in ('topLevelPackages', 'transitivePackages'):
                for package in framework.get(kind, []):
                    for v in package.get('vulnerabilities', []):
                        yield (v.get('severity', '?'), package.get('id'), package.get('resolvedVersion'),
                               v.get('advisoryurl', ''), project.get('path', '').rsplit('/', 1)[-1])

def main(path):
    with open(path, encoding='utf-8-sig') as f:
        report = json.load(f)
    if report.get('problems'):
        print('NuGet vulnerability check could not run:', report['problems'])
        return 1
    found = sorted(set(findings(report)))
    for severity, pid, ver, url, project in found:
        print(f'{severity:9} {pid} {ver} ({project}) {url}')
    blocking = [f for f in found if f[0].lower() in FAIL]
    if blocking:
        print(f'NuGet vulnerability gate FAILED: {len(blocking)} High/Critical finding(s)')
        return 1
    print(f'NuGet vulnerability gate: PASS ({len(found)} lower-severity finding(s))')
    return 0

if __name__ == '__main__':
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    sys.exit(main(sys.argv[1]))
