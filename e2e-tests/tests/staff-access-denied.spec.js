const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Staff without permission (test@gmail.com, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'test@gmail.com', 'Test@54321');
  });

  const deniedPages = ['/StaffAppointments', '/Reports', '/DoctorRequests', '/DoctorReviews'];

  for (const path of deniedPages) {
    test('gets access denied on ' + path, async ({ page }) => {
      await page.goto(path);
      await expect(page).toHaveURL(new RegExp('/Account/AccessDenied\\?ReturnUrl=' + encodeURIComponent(path)));
      await expect(page).toHaveTitle('Access denied - Smart Clinic');
      await expect(page.locator('h2.sc-link-strong')).toHaveText('403');
    });
  }
});