const { test, expect } = require('@playwright/test');

test.describe('Guest on the Doctors page', () => {
  test('shows the page title and at least one doctor card', async ({ page }) => {
    await page.goto('/Doctors');

    await expect(page).toHaveTitle('Doctors - Smart Clinic');

    const cards = page.locator('a.sc-doctor-card');
    await expect(cards.first()).toBeVisible();
  });

  test('opens the doctor details page from a card', async ({ page }) => {
    await page.goto('/Doctors');

    await page.locator('a.sc-doctor-card').first().click();

    await expect(page).toHaveURL(/\/Doctors\/Details\/\d+/);
  });
});