import { defineConfig } from 'vite';
import { resolve } from 'path';

export default defineConfig({
  resolve: {
    alias: {
      '@generated': resolve(__dirname, '../../generated/typescript'),
    },
  },
  publicDir: 'assets',
  server: {
    port: 3000,
    open: true,
  },
});
