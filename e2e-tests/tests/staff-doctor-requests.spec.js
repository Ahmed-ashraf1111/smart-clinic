const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Doctor requests (admin, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'admin@smartclinic.com', 'Admin@12345');
    await page.goto('/DoctorRequests');
  });

  test('page shows title and heading', async ({ page }) => {
    await expect(page).toHaveTitle('Doctor requests - Smart Clinic');
    await expect(page.locator('h2.mb-4')).toHaveText('Doctor requests');
  });

  test('requests table has the expected headers', async ({ page }) => {
    const table = page.locator('.sc-card.p-3 table.align-middle');
    await expect(table).toBeVisible();
    const headers = table.locator('thead th');
    await expect(headers).toHaveText(['Name', 'Email', 'Specialty', 'Title', 'License number', 'Experience', 'Registered', '']);
  });

  test('each request row has an approve form and a reject form', async ({ page }) => {
    const rows = page.locator('.sc-card.p-3 table.align-middle tbody tr');
    const count = await rows.count();
    test.skip(count === 0, 'no pending doctor requests in the database');
    for (let i = 0; i < count; i++) {
      const row = rows.nth(i);
      await expect(row.locator('form[action="/DoctorRequests/Approve"] button[aria-label="Approve"]')).toBeVisible();
      await expect(row.locator('form[action="/DoctorRequests/Reject"] button[aria-label="Reject"]')).toBeVisible();
    }
  });
});