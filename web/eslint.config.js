// Lint (ADR-014, task-specs T-03): feature boundaries, no raw colours outside shared/tokens (TS and CSS),
// react/no-danger = error (ADR-005 v1.1, RV-SEC-10). Runs in CI.
import css from '@eslint/css';
import js from '@eslint/js';
import react from 'eslint-plugin-react';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';
import geoassets from './eslint/geoassets-plugin.js';

export default tseslint.config(
  { ignores: ['node_modules/', 'test-results/', 'playwright-report/', 'blob-report/', 'src/shared/api/schema.d.ts'] },
  {
    files: ['**/*.{js,mjs,ts,tsx}'],
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    languageOptions: { globals: { ...globals.browser, ...globals.node } },
  },
  {
    files: ['src/**/*.{ts,tsx}'],
    plugins: { react, 'react-hooks': reactHooks, geoassets },
    settings: { react: { version: 'detect' } },
    rules: {
      ...reactHooks.configs.recommended.rules,
      'react/no-danger': 'error',
      'react/no-danger-with-children': 'error',
      'react/jsx-no-target-blank': 'error',
      'geoassets/feature-boundaries': 'error',
      'geoassets/no-raw-colours': 'error',
    },
  },
  {
    // Tests hold planted colours on purpose (lint-rules.test.ts); they are not UI.
    files: ['src/test/**'],
    rules: { 'geoassets/no-raw-colours': 'off' },
  },
  {
    files: ['src/**/*.css'],
    plugins: { css, geoassets },
    language: 'css/css',
    rules: {
      'css/no-duplicate-imports': 'error',
      'css/no-invalid-at-rules': 'error',
      'geoassets/no-raw-colours-css': 'error',
    },
  },
);
