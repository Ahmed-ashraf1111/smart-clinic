const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Doctor on admin pages (doctor1, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'doctor1@gmail.com', 'Doctor@12345');
  });

  const deniedPages = ['/Admin/Dashboard', '/Admin/StaffList', '/Admin/CreateStaff'];

  for (const path of deniedPages) {
    test('gets access denied on ' + path, async ({ page }) => {
      await page.goto(path);
      await expect(page).toHaveURL(new RegExp('/Account/AccessDenied\\?ReturnUrl=' + encodeURIComponent(path)));
      await expect(page).toHaveTitle('Access denied - Smart Clinic');
      await expect(page.locator('h2.sc-link-strong')).toHaveText('403');
    });
  }
});