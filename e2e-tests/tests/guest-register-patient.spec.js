const { test, expect } = require('@playwright/test');

test.describe('Guest on the patient registration page', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto('/Account/RegisterPatient');
  });

  test('shows the page title, heading and the registration form', async ({ page }) => {
    await expect(page).toHaveTitle('Register - Smart Clinic');
    await expect(page.locator('h2')).toHaveText('Register');
    await expect(page.locator('form[action="/Account/RegisterPatient"]')).toBeVisible();
  });

  test('has all the registration fields and a submit button', async ({ page }) => {
    const form = page.locator('form[action="/Account/RegisterPatient"]');
    for (const id of ['FullName', 'Email', 'PhoneNumber', 'DateOfBirth', 'Password', 'ConfirmPassword']) {
      await expect(form.locator('#' + id)).toBeVisible();
    }
    await expect(form.locator('button.sc-btn-primary')).toBeVisible();
  });
});