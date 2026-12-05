const { test, expect } = require('@playwright/test');

test.describe('Guest patient registration validation', () => {
  test('empty form shows the required messages and does not leave the page', async ({ page }) => {
    await page.goto('/Account/RegisterPatient');
    const form = page.locator('form[action="/Account/RegisterPatient"]');
    await form.locator('button.sc-btn-primary').click();

    await expect(page).toHaveURL(/\/Account\/RegisterPatient$/);
    await expect(form.locator('[data-valmsg-for="FullName"]')).toHaveText('Full name is required');
    await expect(form.locator('[data-valmsg-for="Email"]')).toHaveText('Email is required');
    await expect(form.locator('[data-valmsg-for="DateOfBirth"]')).toHaveText('Date of birth is required');
    await expect(form.locator('[data-valmsg-for="Password"]')).toHaveText('Password is required');
    await expect(form.locator('[data-valmsg-for="ConfirmPassword"]')).toHaveText('Please confirm your password');
    await expect(form.locator('[data-valmsg-for="PhoneNumber"]')).toBeEmpty();
  });
});