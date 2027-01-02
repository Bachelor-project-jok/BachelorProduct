import { resolve } from 'node:path'
import { defineConfig } from '@playwright/test'


export default defineConfig({
  testDir: 'tests',
  reporter: 'html',


  use: {
    baseURL: 'http://localhost:3000',
    browserName: 'chromium',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },


  webServer: {
    command: 'npm run dev -- --host localhost',
    cwd: resolve(import.meta.dirname, '..', '..', 'src', 'Frontend'),
    url: 'http://localhost:3000',
    reuseExistingServer: !process.env.CI,
  },
})
