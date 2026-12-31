#!/usr/bin/env python3
"""Tests of the three-browser rule (T-17) and the required-parts rule (D-64) of test-report.py. Run from the repository root:
  python3 scripts/trace/test_test_report.py
Each case writes JUnit files like Playwright's (the project name is the <testsuite hostname>), runs the report for a
throw-away release and reads the row of TC-001 (owned by a merged task, so the TC-parts rule does not interfere)."""
import csv, json, os, subprocess, sys, tempfile, unittest

REPORT = os.path.join('scripts', 'trace', 'test-report.py')
RELEASE = 'unittest-tmp'
CSV = os.path.join('docs', '05-qa', 'results', f'{RELEASE}.csv')
NAME = 'TC001_username_in_another_letter_case_signs_in'


def junit(directory, host, failed=False, name=NAME):
    path = os.path.join(directory, f'{host or "other"}-{name}.xml')
    body = '<failure message="x"/>' if failed else ''
    with open(path, 'w', encoding='utf-8') as fh:
        fh.write(f'<testsuites><testsuite name="s" hostname="{host}"><testcase name="{name}" classname="a.spec.ts">{body}</testcase></testsuite></testsuites>')
    return path


def row(*files, parts=None):
    if os.path.exists(CSV): os.remove(CSV)
    env = dict(os.environ, PYTHONUTF8='1')
    if parts is not None: env['TEST_REPORT_PARTS'] = json.dumps(parts)
    try:
        subprocess.run([sys.executable, REPORT, '--release', RELEASE, '--commit', 'c1', '--junit', *files], check=True, capture_output=True, env=env)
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


# D-64: TC-081 has a shell part (e2e job) and a screen part (tc081-screens job). The rule is tested on TC-001 (owned by a
# merged task) with a two-part table, so the TC-parts ownership rule cannot hide the result; TC-081's own table is checked last.
TWO_PARTS = {'TC-001': ['TC001_shell_', 'TC001_screen_']}


class RequiredParts(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.mkdtemp()

    def test_both_parts_passing_is_pass(self):
        r = row(junit(self.d, 'chromium', name='TC001_shell_users_en_390'), junit(self.d, 'chromium', name='TC001_screen_scr10_en_390'), parts=TWO_PARTS)
        self.assertEqual(r['result'], 'Pass')

    def test_shell_part_only_is_notrun_and_names_the_screen_part(self):
        r = row(junit(self.d, 'chromium', name='TC001_shell_users_en_390'), parts=TWO_PARTS)
        self.assertEqual(r['result'], 'NotRun'); self.assertIn('TC001_screen part not in the reports', r['notes'])

    def test_a_failing_screen_test_is_fail(self):
        r = row(junit(self.d, 'chromium', name='TC001_shell_users_en_390'), junit(self.d, 'chromium', failed=True, name='TC001_screen_scr10_ar_390'), parts=TWO_PARTS)
        self.assertEqual(r['result'], 'Fail')

    def test_tc081_is_in_the_default_table(self):
        with open(REPORT, encoding='utf-8') as fh: src = fh.read()
        self.assertIn("{'TC-081':['TC081_shell_','TC081_screen_']}", src)


if __name__ == '__main__':
    unittest.main()
