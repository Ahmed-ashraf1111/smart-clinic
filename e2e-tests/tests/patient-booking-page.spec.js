const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Patient booking page', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'patient1@gmail.com', 'Patient@12345');
    await page.goto('/Booking/Book/2');
  });

  test('shows the day strip and a disabled confirm button', async ({ page }) => {
    await expect(page.locator('#bookingRoot')).toHaveAttribute('data-doctor-id', '2');
    await expect(page.locator('#dayStrip .sc-day').first()).toBeVisible();
    await expect(page.locator('#slotHint')).toContainText('Pick a day');
    await expect(page.locator('#confirmBooking')).toBeDisabled();
  });

  test('picking a day and a slot enables the confirm button', async ({ page }) => {
    await page.locator('#dayStrip .sc-day:not([disabled])').first().click();
    await expect(page.locator('#slotList .sc-slot').first()).toBeVisible();
    await expect(page.locator('#confirmBooking')).toBeDisabled();

    await page.locator('#slotList .sc-slot').first().click();
    await expect(page.locator('#slotList .sc-slot.active')).toHaveCount(1);
    await expect(page.locator('#confirmBooking')).toBeEnabled();
    await expect(page).toHaveURL(/\/Booking\/Book\/2$/);
  });
});