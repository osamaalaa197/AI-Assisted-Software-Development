// The lint rules of ADR-014 / ADR-005 really fail planted violations (task-specs T-03 part 3).
// TC-081: screens are kept to the design system (tokens only, boundaries). TC-065: no HTML injection in React.
import { ESLint } from 'eslint';
import { describe, expect, it } from 'vitest';

const eslint = new ESLint({ cwd: process.cwd() });
async function ruleIds(code: string, filePath: string) {
  const [result] = await eslint.lintText(code, { filePath });
  return result!.messages.map((m) => m.ruleId);
}

describe('lint rules', { timeout: 60_000 }, () => {
  it('TC081_lint_blocks_imports_across_features', async () => {
    const code = "import { AssetListPage } from '../../assets/pages/AssetListPage';\nexport const x = AssetListPage;\n";
    expect(await ruleIds(code, 'src/features/users/pages/Planted.tsx')).toContain('geoassets/feature-boundaries');
  });

  it('TC081_lint_blocks_shared_importing_a_feature', async () => {
    const code = "import { useSession } from '../../features/auth/hooks/useSession';\nexport const x = useSession;\n";
    expect(await ruleIds(code, 'src/shared/ui/Planted.tsx')).toContain('geoassets/feature-boundaries');
  });

  it('TC081_lint_allows_a_feature_to_use_shared_and_itself', async () => {
    const code = "import { Page } from '../../../shared/ui/Page';\nimport { useSession } from '../hooks/useSession';\nexport const x = [Page, useSession];\n";
    expect(await ruleIds(code, 'src/features/auth/pages/Planted.tsx')).toEqual([]);
  });

  it.each([
    ["export const c = '#B3261E';\n"],
    ['export const c = `rgba(0,0,0,.5)`;\n'],
    ["export const s = { color: 'hsl(10 20% 30%)' };\n"],
  ])('TC081_lint_blocks_raw_colours_in_code %#', async (code) => {
    expect(await ruleIds(code, 'src/features/dashboard/pages/Planted.tsx')).toContain('geoassets/no-raw-colours');
  });

  it.each([['.x { color: #fff; }\n'], ['.x { background: rgba(0, 0, 0, .4); }\n'], ['.x { border-color: red; }\n']])(
    'TC081_lint_blocks_raw_colours_in_css %#',
    async (code) => {
      expect(await ruleIds(code, 'src/features/dashboard/planted.css')).toContain('geoassets/no-raw-colours-css');
    },
  );

  it('TC081_lint_allows_colours_in_tokens_and_var_elsewhere', async () => {
    expect(await ruleIds(':root { --x: #fff; }\n', 'src/shared/tokens/planted.css')).toEqual([]);
    expect(await ruleIds('.x { color: var(--text); background: transparent; }\n', 'src/shared/ui/planted.css')).toEqual([]);
  });

  it('TC065_lint_forbids_dangerouslySetInnerHTML', async () => {
    const code = "export const X = ({ h }: { h: string }) => <div dangerouslySetInnerHTML={{ __html: h }} />;\n";
    expect(await ruleIds(code, 'src/features/assets/pages/Planted.tsx')).toContain('react/no-danger');
  });
});
