const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Doctor schedules page', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'doctor1@gmail.com', 'Doctor@12345');
    await page.goto('/Doctor/Schedules');
  });

  test('shows the page title and heading', async ({ page }) => {
    await expect(page).toHaveTitle('My schedule - Smart Clinic');
    await expect(page.locator('h3')).toHaveText('My schedule');
  });

  test('lists schedule cards with a toggle form and a delete form', async ({ page }) => {
    const first = page.locator('.sc-card.p-4.h-100').first();
    await expect(first).toBeVisible();
    await expect(first.locator('form[action="/Doctor/ToggleSchedule"]')).toBeVisible();
    await expect(first.locator('form[action="/Doctor/DeleteSchedule"]')).toBeVisible();
  });
});