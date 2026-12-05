const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Patient notifications page', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'patient1@gmail.com', 'Patient@12345');
    await page.goto('/Notifications');
  });

  test('shows the page title, heading and the mark all as read form', async ({ page }) => {
    await expect(page).toHaveTitle('Notifications - Smart Clinic');
    await expect(page.locator('h3')).toHaveText('Notifications');
    await expect(page.locator('form[action="/Notifications/MarkAllRead"] button')).toBeVisible();
  });

  test('lists notifications with a title and a text', async ({ page }) => {
    const first = page.locator('.sc-card.p-0.overflow-hidden a.sc-notif-item').first();
    await expect(first).toBeVisible();
    await expect(first.locator('.sc-notif-title')).not.toBeEmpty();
    await expect(first.locator('.sc-notif-text').first()).not.toBeEmpty();
  });

  test('navbar bell has a badge and a view all link', async ({ page }) => {
    await expect(page.locator('#notifBadge')).toBeVisible();
    await expect(page.locator('a.sc-notif-all')).toHaveAttribute('href', '/Notifications');
  });
});
