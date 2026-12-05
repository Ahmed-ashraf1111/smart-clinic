const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Access control', () => {
  test('guest is sent to login with a returnUrl for the admin dashboard', async ({ page }) => {
    await page.goto('/Admin/Dashboard');
    await expect(page).toHaveURL(/\/Account\/Login\?ReturnUrl=%2FAdmin%2FDashboard/);
    await expect(page).toHaveTitle('Login - Smart Clinic');
  });

  test('patient gets access denied on the admin dashboard', async ({ page }) => {
    await loginAs(page, 'patient1@gmail.com', 'Patient@12345');
    await page.goto('/Admin/Dashboard');
    await expect(page).toHaveURL(/\/Account\/AccessDenied\?ReturnUrl=%2FAdmin%2FDashboard/);
    await expect(page).toHaveTitle('Access denied - Smart Clinic');
  });

  test('patient gets access denied on the doctor appointments page', async ({ page }) => {
    await loginAs(page, 'patient1@gmail.com', 'Patient@12345');
    await page.goto('/DoctorAppointments');
    await expect(page).toHaveURL(/\/Account\/AccessDenied\?ReturnUrl=%2FDoctorAppointments/);
    await expect(page).toHaveTitle('Access denied - Smart Clinic');
  });
});