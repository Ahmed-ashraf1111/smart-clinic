const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Staff complaints list (test@gmail.com, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'test@gmail.com', 'Test@54321');
    await page.goto('/StaffComplaints');
  });

  test('page shows title and heading', async ({ page }) => {
    await expect(page).toHaveTitle('Complaints - Smart Clinic');
    await expect(page.locator('h3.mb-1')).toHaveText('Complaints');
  });

  test('three tabs exist and Open is active by default', async ({ page }) => {
    await expect(page.locator('#complaintTabs button.nav-link')).toHaveCount(3);
    await expect(page.locator('#open-tab')).toHaveClass(/active/);
    await expect(page.locator('#inreview-tab')).not.toHaveClass(/active/);
    await expect(page.locator('#resolved-tab')).not.toHaveClass(/active/);
  });

  test('tab counts match the cards or the empty state in each pane', async ({ page }) => {
    const panes = [
      { tab: '#open-tab', pane: '#openPane' },
      { tab: '#inreview-tab', pane: '#inreviewPane' },
      { tab: '#resolved-tab', pane: '#resolvedPane' }
    ];

    for (const item of panes) {
      await page.locator(item.tab).click();
      await expect(page.locator(item.pane)).toBeVisible();

      const text = await page.locator(item.tab).innerText();
      const match = text.match(/\((\d+)\)/);
      expect(match).not.toBeNull();
      const expected = parseInt(match[1], 10);

      const cards = page.locator(item.pane + ' a.sc-doctor-card[href*="/StaffComplaints/Details/"]');
      await expect(cards).toHaveCount(expected);

      if (expected === 0) {
        await expect(page.locator(item.pane + ' .bi-inbox')).toBeVisible();
      }
    }
  });

  test('every complaint card has a label and a details link', async ({ page }) => {
    const cards = page.locator('a.sc-doctor-card[href*="/StaffComplaints/Details/"]');
    const count = await cards.count();
    for (let i = 0; i < count; i++) {
      const label = await cards.nth(i).getAttribute('aria-label');
      expect(label.trim().length).toBeGreaterThan(0);
      await expect(cards.nth(i).locator('h5.mb-3')).not.toBeEmpty();
    }
  });

  test('complaint details page shows the reply form without saving', async ({ page }) => {
const tabIds = ['open', 'inreview', 'resolved'];
    let target = null;
    for (const id of tabIds) {
      await page.locator('#' + id + '-tab').click();
      if (await page.locator('#' + id + 'Pane a.sc-doctor-card[href*="/StaffComplaints/Details/"]').count() > 0) { target = id; break; }
    }
    expect(target).not.toBeNull();
    await page.locator('#' + target + 'Pane a.sc-doctor-card[href*="/StaffComplaints/Details/"]').first().click();
    await page.waitForURL(/\/StaffComplaints\/Details\/\d+/);

    await expect(page).toHaveTitle('Complaint - Smart Clinic');
    await expect(page.locator('h4.mb-3').first()).not.toBeEmpty();

    const form = page.locator('form[action="/StaffComplaints/Reply"]');
    await expect(form).toHaveCount(1);
    await expect(form.locator('select#Status option')).toHaveText(['Open', 'In review', 'Resolved']);
    await expect(form.locator('textarea#Response')).toBeVisible();
    await expect(form.locator('button.sc-btn-primary[type="submit"]')).toBeVisible();
    await expect(page.locator('a.sc-icon-btn[href="/StaffComplaints"]')).toBeVisible();
  });
});