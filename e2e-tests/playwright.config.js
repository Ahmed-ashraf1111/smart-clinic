// Playwright settings for the Smart Clinic UI tests
const { defineConfig, devices } = require('@playwright/test');

module.exports = defineConfig({
  testDir: './tests',
  timeout: 30000,

  // One worker because the tests share the same local database
  workers: 1,
  fullyParallel: false,

  reporter: [['html', { open: 'never' }], ['list']],

  use: {
    baseURL: 'https://localhost:7270',
    // The local site uses the ASP.NET development certificate
    ignoreHTTPSErrors: true,
    locale: 'en-US',
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
  },

  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] } },
  ],
});