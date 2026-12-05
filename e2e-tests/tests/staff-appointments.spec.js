const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Staff appointments (test2, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'test2@gmail.com', 'Test@54321');
  });

  test('list page shows doctor cards with links to details', async ({ page }) => {
    await page.goto('/StaffAppointments');
    await expect(page).toHaveTitle('Appointments - Smart Clinic');
    await expect(page.locator('h3.mb-1')).toHaveText('Appointments');

    const cards = page.locator('a.sc-doctor-card[href*="/StaffAppointments/Details/"]');
    expect(await cards.count()).toBeGreaterThan(0);

    const label = await cards.first().getAttribute('aria-label');
    expect(label.trim().length).toBeGreaterThan(0);
  });

  test('clicking the first doctor card opens the details page', async ({ page }) => {
    await page.goto('/StaffAppointments');
    await page.locator('a.sc-doctor-card[href*="/StaffAppointments/Details/"]').first().click();
    await page.waitForURL(/\/StaffAppointments\/Details\/\d+/);

    await expect(page).toHaveTitle('Appointments - Smart Clinic');
    await expect(page.locator('h4.mb-0').first()).not.toBeEmpty();
    await expect(page.locator('a[aria-label="Back"][href="/StaffAppointments"]')).toBeVisible();

    const badges = page.locator('.sc-card.p-3 .sc-status-badge');
    expect(await badges.count()).toBeGreaterThan(0);
  });
});