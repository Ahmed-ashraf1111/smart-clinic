async function loginAs(page, email, password) {
  await page.goto('/Account/Login');

  await page.locator('#Email').fill(email);
  await page.locator('#Password').fill(password);
  await page.locator('form[action="/Account/Login"] button[type="submit"]').click();

  await page.waitForURL(url => !url.pathname.startsWith('/Account/Login'));
}

module.exports = { loginAs };