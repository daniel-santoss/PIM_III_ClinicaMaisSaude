import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import tseslint from 'typescript-eslint'
import { defineConfig, globalIgnores } from 'eslint/config'

export default defineConfig([
  // api-contrato.ts é gerado do contrato da API (npm run tipos:api).
  globalIgnores(['dist', 'src/lib/api-contrato.ts']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      ecmaVersion: 2020,
      globals: globals.browser,
    },
  },
  {
    // Chamadas à API passam pelo cliente único (src/lib/api.ts, docs/adr/0012): ele põe o token e
    // lança ApiError com a mensagem da API. As chamadas antigas estão em eslint-suppressions.json
    // e migram aos poucos; ao migrar uma tela, rode: npx eslint . --prune-suppressions
    files: ['src/**/*.{ts,tsx}'],
    ignores: ['src/lib/api.ts', 'src/fetchInterceptor.ts', 'src/**/*.test.{ts,tsx}'],
    rules: {
      'no-restricted-globals': ['error', {
        name: 'fetch',
        message: 'Use api de src/lib/api.ts: ele põe o token e lança ApiError com a mensagem da API.',
      }],
    },
  },
])
