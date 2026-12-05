const { test, expect } = require('@playwright/test');

test.describe('Patient login', () => {
  test('a patient can log in and leaves the login page', async ({ page }) => {
    await page.goto('/Account/Login');

    await page.locator('#Email').fill('patient1@gmail.com');
    await page.locator('#Password').fill('Patient@12345');
    await page.locator('form[action="/Account/Login"] button[type="submit"]').click();

    await expect(page).toHaveURL('/');
    await expect(page.locator('form[action="/Account/Logout"] button')).toBeVisible();
  });
});
