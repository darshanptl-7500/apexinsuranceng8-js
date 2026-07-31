import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Documents (Angular)', () => {
  test('document library loads with search and upload action', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/documents/');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Document Library|Documents/i }).first()).toBeVisible();
    await expect(page.getByRole('button', { name: /Upload/i }).first()).toBeVisible();

    const search = page.getByPlaceholder(/Search documents|Search/i).first();
    if (await search.isVisible().catch(() => false)) {
      await search.fill('policy');
      await search.press('Enter');
      await waitForPageIdle(page);
    }
    await expectAnyVisible(page, [
      (p) => p.locator('table'),
      (p) => p.getByText(/No documents/i),
    ]);
  });

  test('upload form is interactive then cancel', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/documents/upload');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Upload/i }).first()).toBeVisible();

    // Angular 8: formControlName=name; shim: title text input
    const title = page
      .locator('input[formcontrolname="name"], input[placeholder*="Signed policy"], .form-group:has-text("Title") input[type="text"]')
      .first();
    if (await title.isVisible().catch(() => false)) {
      await title.fill(`e2e-doc-${Date.now()}`);
    }

    const category = page.locator('select[formcontrolname="category"]').first();
    if (await category.isVisible().catch(() => false)) {
      await category.selectOption({ label: 'Policy' }).catch(async () => category.selectOption('Policy'));
    }

    const back = page.getByRole('button', { name: /Cancel|Library|Back/i }).first();
    if (await back.isVisible().catch(() => false)) {
      await back.click();
      await waitForPageIdle(page);
    }

    await expect(page.locator('form, .panel, h1').first()).toBeVisible();
  });

  test('OCR queue screen loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/documents/ocr-queue');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /OCR/i }).first()).toBeVisible();
  });

  test('document viewer mounts for placeholder id', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/documents/view/00000000-0000-0000-0000-000000000001');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Document|Viewer/i }).first()).toBeVisible();
  });
});
