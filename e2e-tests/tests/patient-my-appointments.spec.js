const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Patient my appointments page', () => {
  test('shows the page title, heading and both tabs', async ({ page }) => {
    await loginAs(page, 'patient1@gmail.com', 'Patient@12345');
    await page.goto('/Booking/MyAppointments');

    await expect(page).toHaveTitle('My appointments - Smart Clinic');
    await expect(page.locator('h3')).toHaveText('My appointments');
    await expect(page.locator('#upcoming-tab')).toContainText('Upcoming');
    await expect(page.locator('#past-tab')).toContainText('Past');
  });

  test('switches to the Past tab', async ({ page }) => {
    await loginAs(page, 'patient1@gmail.com', 'Patient@12345');
    await page.goto('/Booking/MyAppointments');

    await page.locator('#past-tab').click();

    await expect(page.locator('#pastPane')).toBeVisible();
    await expect(page.locator('#upcomingPane')).toBeHidden();
  });
});