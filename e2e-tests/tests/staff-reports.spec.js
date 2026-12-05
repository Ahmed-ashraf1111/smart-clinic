const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Staff reports (test2, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'test2@gmail.com', 'Test@54321');
    await page.goto('/Reports');
  });

  test('page shows title and heading', async ({ page }) => {
    await expect(page).toHaveTitle('Reports - Smart Clinic');
    await expect(page.locator('h2.mb-4')).toHaveText('Reports');
  });

  test('stat cards show numeric values', async ({ page }) => {
    const labels = [
      'Approved doctors',
      'Pending appointments',
      'Confirmed appointments',
      'Completed appointments',
      'Cancelled appointments',
      'Total complaints'
    ];

    for (const label of labels) {
      const card = page.locator('.sc-card.p-4.h-100').filter({
        has: page.locator('i[aria-label="' + label + '"]')
      });
      await expect(card).toHaveCount(1);
      await expect(card.locator('.sc-stat-number')).toHaveText(/^\d+$/);
    }
  });

  test('doctors table has headers and at least one row', async ({ page }) => {
    const table = page.locator('table.align-middle');
    await expect(table.locator('thead th')).toHaveText(['Doctor', 'Appointments', 'Completed', 'Rating']);
    expect(await table.locator('tbody tr').count()).toBeGreaterThan(0);
  });
});