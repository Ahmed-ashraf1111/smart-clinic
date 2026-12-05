const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Admin pages (admin, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'admin@smartclinic.com', 'Admin@12345');
  });

  test('dashboard shows the title, heading and stat cards with numbers', async ({ page }) => {
    await page.goto('/Admin/Dashboard');
    await expect(page).toHaveTitle('Dashboard - Smart Clinic');
    await expect(page.locator('h2.mb-4')).toHaveText('Dashboard');
    const numbers = page.locator('.sc-stat-number');
    expect(await numbers.count()).toBeGreaterThan(0);
    const texts = await numbers.allInnerTexts();
    for (const t of texts) {
      expect(t.trim()).toMatch(/^\d+$/);
    }
  });

  test('dashboard cards link to the management pages', async ({ page }) => {
    await page.goto('/Admin/Dashboard');
    await expect(page.locator('a[href="/ManageDoctors"] .sc-card').first()).toBeVisible();
    await expect(page.locator('a[href="/DoctorRequests"] .sc-card').first()).toBeVisible();
    await expect(page.locator('a[href="/StaffComplaints"] .sc-card').first()).toBeVisible();
    await expect(page.locator('a[href="/StaffAppointments"] .sc-card').first()).toBeVisible();
  });

  test('staff list shows the title, headers and a create link', async ({ page }) => {
    await page.goto('/Admin/StaffList');
    await expect(page).toHaveTitle('Staff - Smart Clinic');
    await expect(page.locator('h2.mb-0')).toHaveText('Staff');
    await expect(page.locator('a.sc-btn-primary[href="/Admin/CreateStaff"]')).toBeVisible();
    const headers = page.locator('.sc-card.p-3 table.align-middle thead th');
    await expect(headers).toHaveText(['Name', 'Email', 'Permissions', 'Status', '']);
  });

  test('each staff row has an edit link and a toggle form', async ({ page }) => {
    await page.goto('/Admin/StaffList');
    const rows = page.locator('.sc-card.p-3 table.align-middle tbody tr');
    const count = await rows.count();
    expect(count).toBeGreaterThan(0);
    for (let i = 0; i < count; i++) {
      const row = rows.nth(i);
      await expect(row.locator('a[aria-label="Edit"][href*="/Admin/EditStaff/"]')).toBeVisible();
      await expect(row.locator('form[action="/Admin/ToggleStaffActive"]')).toHaveCount(1);
    }
  });

  test('create staff form has the fields and six permission checkboxes', async ({ page }) => {
    await page.goto('/Admin/CreateStaff');
    await expect(page).toHaveTitle('Create staff - Smart Clinic');
    await expect(page.locator('h2.mb-1')).toHaveText('Create staff');
    const form = page.locator('form[action="/Admin/CreateStaff"]');
    await expect(form.locator('input[type="text"]').first()).toBeVisible();
    await expect(form.locator('#Email')).toBeVisible();
    await expect(form.locator('#TemporaryPassword')).toBeVisible();
    await expect(form.locator('input[name="SelectedPermissions"]')).toHaveCount(6);
  });
});