const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Doctor appointments page', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'doctor1@gmail.com', 'Doctor@12345');
    await page.goto('/DoctorAppointments');
  });

  test('shows the page title, heading and the list container', async ({ page }) => {
    await expect(page).toHaveTitle('Appointments - Smart Clinic');
    await expect(page.locator('h3')).toHaveText('Appointments');
    await expect(page.locator('#appointmentListRoot')).toHaveAttribute('data-list-url', '/DoctorAppointments/List');
  });

  test('lists appointment cards with a patient name and a status badge', async ({ page }) => {
    const cards = page.locator('#appointmentListRoot .sc-card');
    await expect(cards.first()).toBeVisible();
    await expect(cards.first().locator('h6')).not.toBeEmpty();
    await expect(cards.first().locator('.sc-status-badge')).not.toBeEmpty();
  });
});