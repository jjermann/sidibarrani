const eslint = require('@eslint/js');
const tseslint = require('typescript-eslint');
const angular = require('angular-eslint');
const prettierConfig = require('eslint-config-prettier');
const vitest = require('@vitest/eslint-plugin');
const stylistic = require('@stylistic/eslint-plugin');

module.exports = tseslint.config(
  {
    ignores: ['src/app/api/schema.ts', 'dist/**', '.angular/**', 'coverage/**', '*.mjs', '*.config.ts'],
  },
  {
    files: ['**/*.ts'],
    extends: [
      eslint.configs.recommended,
      ...tseslint.configs.strictTypeChecked,
      ...tseslint.configs.stylisticTypeChecked,
      ...angular.configs.tsRecommended,
      prettierConfig,
    ],
    languageOptions: {
      parserOptions: {
        projectService: true,
        tsconfigRootDir: __dirname,
      },
    },
    processor: angular.processInlineTemplates,
    plugins: { '@stylistic': stylistic },
    rules: {
      '@stylistic/padding-line-between-statements': ['error', { blankLine: 'always', prev: '*', next: 'return' }],
      '@angular-eslint/directive-selector': ['error', { type: 'attribute', prefix: 'app', style: 'camelCase' }],
      '@angular-eslint/component-selector': ['error', { type: 'element', prefix: 'app', style: 'kebab-case' }],
      '@typescript-eslint/explicit-function-return-type': ['error', { allowExpressions: true }],
      '@typescript-eslint/explicit-member-accessibility': ['error', { accessibility: 'explicit' }],
      '@typescript-eslint/no-inferrable-types': 'off',
      // The guideline prefers explicit types, also where they could be inferred.
      '@typescript-eslint/no-unnecessary-type-annotations': 'off',
      '@typescript-eslint/switch-exhaustiveness-check': ['error', { considerDefaultExhaustiveForUnions: true }],
      '@typescript-eslint/restrict-template-expressions': ['error', { allowNumber: true }],
      '@typescript-eslint/no-extraneous-class': ['error', { allowWithDecorator: true }],
    },
  },
  {
    files: ['**/*.spec.ts', 'src/app/testing/**/*.ts'],
    rules: {
      '@typescript-eslint/no-non-null-assertion': 'off',
      '@typescript-eslint/no-empty-function': 'off',
      '@typescript-eslint/require-await': 'off',
    },
  },
  {
    files: ['**/*.spec.ts'],
    plugins: { vitest },
    rules: {
      ...vitest.configs.recommended.rules,
      'vitest/consistent-test-it': ['error', { fn: 'it', withinDescribe: 'it' }],
      'vitest/valid-title': ['error', { mustMatch: { it: ['^should ', 'An `it` title states the expected behaviour: "should …".'] } }],
      'vitest/max-nested-describe': ['error', { max: 2 }],
      'vitest/require-top-level-describe': 'error',
      'vitest/prefer-hooks-on-top': 'error',
      'vitest/prefer-hooks-in-order': 'error',
    },
  },
  {
    files: ['src/app/**/*.ts'],
    ignores: ['src/app/**/*.spec.ts', 'src/app/testing/**', 'src/app/texts/texts.ts'],
    rules: {
      'no-restricted-syntax': [
        'error',
        { selector: 'Literal[value=/[äöüÄÖÜß]/]', message: 'German text belongs in texts/texts.ts.' },
        { selector: 'TemplateElement[value.raw=/[äöüÄÖÜß]/]', message: 'German text belongs in texts/texts.ts.' },
      ],
    },
  },
  {
    files: ['src/app/**/*.ts'],
    ignores: ['src/app/**/*.spec.ts', 'src/app/cards/**'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              group: ['**/texts/texts'],
              importNames: ['CARD_NAMES'],
              message: 'What a suit or a card is called depends on the deck: ask `Suits`.',
            },
          ],
        },
      ],
    },
  },
  {
    files: ['**/*.html'],
    ignores: ['src/index*.html'],
    extends: [...angular.configs.templateRecommended, prettierConfig],
    rules: {
      '@angular-eslint/template/i18n': ['error', { checkId: false, checkText: true, checkAttributes: false }],
    },
  },
);
