const { test, expect } = require('@playwright/test');

test.describe('Guest on the Home page', () => {
  test('shows the page title and the navbar brand', async ({ page }) => {
    await page.goto('/');

    await expect(page).toHaveTitle('Home - Smart Clinic');

    const brand = page.locator('a.navbar-brand');
    await expect(brand).toBeVisible();
    await expect(brand).toHaveText('Smart Clinic');
  });
});