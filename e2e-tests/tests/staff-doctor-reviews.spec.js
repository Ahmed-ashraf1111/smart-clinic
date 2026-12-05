const { test, expect } = require('@playwright/test');
const { loginAs } = require('../helpers/login');

test.describe('Staff doctor reviews list (test2, read only)', () => {
  test.beforeEach(async ({ page }) => {
    await loginAs(page, 'test2@gmail.com', 'Test@54321');
    await page.goto('/DoctorReviews');
  });

  test('page shows title and heading', async ({ page }) => {
    await expect(page).toHaveTitle('Doctor reviews - Smart Clinic');
    await expect(page.locator('h3.mb-1')).toHaveText('Doctor reviews');
  });

  test('doctor cards link to the review details', async ({ page }) => {
    const cards = page.locator('a.sc-doctor-card[href*="/DoctorReviews/Details/"]');
    expect(await cards.count()).toBeGreaterThan(0);

    const first = cards.first();
    const label = await first.getAttribute('aria-label');
    expect(label.trim().length).toBeGreaterThan(0);
    await expect(first.locator('h5.mb-0')).not.toBeEmpty();
  });

  test('first doctor card opens the details page', async ({ page }) => {
    await page.locator('a.sc-doctor-card[href*="/DoctorReviews/Details/"]').first().click();
    await page.waitForURL(/\/DoctorReviews\/Details\/\d+/);

    await expect(page).toHaveTitle('Doctor reviews - Smart Clinic');
    await expect(page.locator('h4.mb-0').first()).not.toBeEmpty();
    await expect(page.locator('a[aria-label="Back"][href="/DoctorReviews"]')).toBeVisible();

    const reviewCards = page.locator('.sc-card.p-3');
    const count = await reviewCards.count();
    for (let i = 0; i < count; i++) {
      await expect(reviewCards.nth(i).locator('i.bi-star, i.bi-star-fill')).toHaveCount(5);
    }
  });
});