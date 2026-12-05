const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Staff manage doctors (test2, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'test2@gmail.com', 'Test@54321');
    await page.goto('/ManageDoctors');
  });

  test('page shows title and heading', async ({ page }) => {
    await expect(page).toHaveTitle('Manage doctors - Smart Clinic');
    await expect(page.locator('h2.mb-4')).toHaveText('Manage doctors');
  });

  test('doctors table has headers', async ({ page }) => {
    const table = page.locator('.sc-card.p-3 table.align-middle');
    await expect(table.locator('thead th')).toHaveText(['Name', 'Email', 'Specialty', 'Rating', 'Status', '']);
  });

  test('each row shows email, status and a toggle form', async ({ page }) => {
    const rows = page.locator('.sc-card.p-3 table.align-middle tbody tr');
    expect(await rows.count()).toBeGreaterThan(0);

    const first = rows.first();
    await expect(first.locator('td').nth(1)).toContainText('@');
    await expect(first.locator('span.sc-status')).toBeVisible();
    await expect(first.locator('form[action="/ManageDoctors/ToggleActive"] button[type="submit"]')).toBeVisible();
  });
});