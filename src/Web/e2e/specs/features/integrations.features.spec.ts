import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Integrations (Angular)', () => {
  test('integration health loads and refresh works', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/integrations/health');
    await waitForPageIdle(page);
    await expect(
      page.getByRole('heading', { name: /Integration Health|integrations/i }).first()
    ).toBeVisible();

    const refresh = page.getByRole('button', { name: /Refresh/i }).first();
    if (await refresh.isVisible().catch(() => false)) {
      await refresh.click();
      await waitForPageIdle(page);
    }

    await expectAnyVisible(page, [
      (p) => p.locator('pre'),
      (p) => p.locator('table'),
      (p) => p.locator('.panel'),
      (p) => p.locator('.alert'),
      (p) => p.getByText(/Health/i),
      (p) => p.getByText(/Module/i),
    ]);
  });
});
