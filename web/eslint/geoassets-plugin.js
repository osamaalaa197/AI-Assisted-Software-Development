// Project lint rules of ADR-014 (task-specs T-03): feature boundaries and "no raw colours outside tokens".
import path from 'node:path';

const SRC = `${path.sep}src${path.sep}`;

/** Which part of web/src a file belongs to: app, shared, feature:<name>, test or other. */
export function zoneOf(file) {
  const normal = path.normalize(file);
  const at = normal.lastIndexOf(SRC);
  if (at < 0) return 'other';
  const [top, name] = normal.slice(at + SRC.length).split(path.sep);
  if (top === 'features' && name) return `feature:${name}`;
  if (top === 'app' || top === 'shared' || top === 'test') return top;
  return 'other';
}

const featureBoundaries = {
  meta: {
    type: 'problem',
    docs: { description: 'A feature imports only from shared/ (and itself); shared/ imports no feature or app code (ADR-014).' },
    messages: {
      crossFeature: '{{from}} must not import from {{to}}: move what both need to shared/ (ADR-014).',
      sharedUp: 'shared/ must not import from {{to}} (ADR-014).',
      featureToApp: '{{from}} must not import from app/ (ADR-014).',
    },
    schema: [],
  },
  create(context) {
    const file = context.filename;
    const from = zoneOf(file);
    function check(node, source) {
      if (typeof source !== 'string' || !source.startsWith('.')) return;
      const to = zoneOf(path.resolve(path.dirname(file), source));
      if (from.startsWith('feature:') && to.startsWith('feature:') && to !== from) {
        context.report({ node, messageId: 'crossFeature', data: { from, to } });
      } else if (from === 'shared' && (to === 'app' || to.startsWith('feature:'))) {
        context.report({ node, messageId: 'sharedUp', data: { to } });
      } else if (from.startsWith('feature:') && to === 'app') {
        context.report({ node, messageId: 'featureToApp', data: { from } });
      }
    }
    return {
      ImportDeclaration: (node) => check(node, node.source.value),
      ExportNamedDeclaration: (node) => node.source && check(node, node.source.value),
      ExportAllDeclaration: (node) => check(node, node.source.value),
      ImportExpression: (node) => node.source.type === 'Literal' && check(node, node.source.value),
    };
  },
};

const RAW_COLOUR = /#[0-9a-f]{3,4}\b|#[0-9a-f]{6}\b|#[0-9a-f]{8}\b|\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch)\(/i;
const NAMED_COLOURS = new Set(['white', 'black', 'red', 'green', 'blue', 'yellow', 'orange', 'purple', 'gray', 'grey', 'silver', 'maroon', 'navy', 'teal', 'olive', 'lime', 'aqua', 'fuchsia', 'pink', 'brown', 'gold']);
const isTokenFile = (file) => path.normalize(file).includes(`${SRC}shared${path.sep}tokens${path.sep}`);

const noRawColoursScript = {
  meta: {
    type: 'problem',
    docs: { description: 'Colours come only from shared/tokens (ADR-014, design-system README §4).' },
    messages: { raw: 'Raw colour "{{value}}" outside shared/tokens: use a token (var(--…)).' },
    schema: [],
  },
  create(context) {
    if (isTokenFile(context.filename)) return {};
    const check = (node, text) => {
      const match = typeof text === 'string' ? text.match(RAW_COLOUR) : null;
      if (match) context.report({ node, messageId: 'raw', data: { value: match[0] } });
    };
    return {
      Literal: (node) => check(node, node.value),
      TemplateElement: (node) => check(node, node.value.raw),
      JSXText: (node) => check(node, node.value),
    };
  },
};

const noRawColoursCss = {
  meta: {
    type: 'problem',
    docs: { description: 'CSS colours come only from shared/tokens (ADR-014, design-system README §4).' },
    messages: { raw: 'Raw colour "{{value}}" outside shared/tokens: use a token (var(--…)).' },
    schema: [],
  },
  create(context) {
    if (isTokenFile(context.filename)) return {};
    const report = (node, value) => context.report({ loc: node.loc, messageId: 'raw', data: { value } });
    return {
      Hash: (node) => report(node, `#${node.value}`),
      Function: (node) => /^(rgba?|hsla?|hwb|lab|lch|oklab|oklch)$/i.test(node.name) && report(node, `${node.name}()`),
      Identifier: (node) => NAMED_COLOURS.has(node.name.toLowerCase()) && report(node, node.name),
    };
  },
};

export default {
  meta: { name: 'geoassets' },
  rules: {
    'feature-boundaries': featureBoundaries,
    'no-raw-colours': noRawColoursScript,
    'no-raw-colours-css': noRawColoursCss,
  },
};
