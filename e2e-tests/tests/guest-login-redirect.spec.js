const { test, expect } = require('@playwright/test');

test.describe('Guest booking redirect', () => {
  test('booking icon sends a guest to login with a returnUrl', async ({ page }) => {
    await page.goto('/Doctors/Details/2');

    await page.locator('a[href*="/Account/Login?returnUrl="]').click();

    await expect(page).toHaveURL(/\/Account\/Login\?returnUrl=%2FBooking%2FBook%2F2/);
  });
});