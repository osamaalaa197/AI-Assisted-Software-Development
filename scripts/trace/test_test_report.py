#!/usr/bin/env python3
"""Tests of the three-browser rule of test-report.py (T-17). Run from the repository root:
  python3 scripts/trace/test_test_report.py
Each case writes JUnit files like Playwright's (the project name is the <testsuite hostname>), runs the report for a
throw-away release and reads the row of TC-001 (owned by a merged task, so the TC-parts rule does not interfere)."""
import csv, os, subprocess, sys, tempfile, unittest

REPORT = os.path.join('scripts', 'trace', 'test-report.py')
RELEASE = 'unittest-tmp'
CSV = os.path.join('docs', '05-qa', 'results', f'{RELEASE}.csv')
NAME = 'TC001_username_in_another_letter_case_signs_in'


def junit(directory, host, failed=False, name=NAME):
    path = os.path.join(directory, f'{host or "other"}-{name[:6]}.xml')
    body = '<failure message="x"/>' if failed else ''
    with open(path, 'w', encoding='utf-8') as fh:
        fh.write(f'<testsuites><testsuite name="s" hostname="{host}"><testcase name="{name}" classname="a.spec.ts">{body}</testcase></testsuite></testsuites>')
    return path


def row(*files):
    if os.path.exists(CSV): os.remove(CSV)
    try:
        subprocess.run([sys.executable, REPORT, '--release', RELEASE, '--commit', 'c1', '--junit', *files], check=True, capture_output=True)
        return {r['tc']: r for r in csv.DictReader(open(CSV, encoding='utf-8'))}['TC-001']
    finally:
        if os.path.exists(CSV): os.remove(CSV)


class ThreeBrowsers(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.mkdtemp()

    def test_pass_on_all_three_is_pass(self):
        self.assertEqual(row(*[junit(self.d, b) for b in ('chrome', 'msedge', 'firefox')])['result'], 'Pass')

    def test_a_missing_browser_is_notrun_and_named(self):
        r = row(junit(self.d, 'chrome'), junit(self.d, 'msedge'))
        self.assertEqual(r['result'], 'NotRun'); self.assertIn('firefox', r['notes'])

    def test_a_failure_on_one_browser_is_fail(self):
        r = row(junit(self.d, 'chrome'), junit(self.d, 'msedge', failed=True), junit(self.d, 'firefox'))
        self.assertEqual(r['result'], 'Fail'); self.assertIn('msedge', r['notes'])

    def test_a_fail_from_another_source_wins_over_three_passes(self):
        # Vitest / dotnet report without a Playwright project name
        r = row(*[junit(self.d, b) for b in ('chrome', 'msedge', 'firefox')], junit(self.d, '', failed=True, name='TC001_unit_check'))
        self.assertEqual(r['result'], 'Fail')

    def test_a_webkit_failure_wins_over_three_passes(self):
        r = row(*[junit(self.d, b) for b in ('chrome', 'msedge', 'firefox')], junit(self.d, 'webkit', failed=True, name='TC001_webkit_check'))
        self.assertEqual(r['result'], 'Fail')

    def test_a_fail_listed_first_also_wins(self):
        r = row(junit(self.d, 'webkit', failed=True, name='TC001_webkit_check'), *[junit(self.d, b) for b in ('chrome', 'msedge', 'firefox')])
        self.assertEqual(r['result'], 'Fail')


if __name__ == '__main__':
    unittest.main()
