import { test, expect } from '../helpers/auth.fixture';
import { DIRECT_NAV_SCREENS, ID_SCREENS } from '../fixtures/screens';
import { expectNoFatalBlank, expectScreenLoaded, gotoHash } from '../helpers/navigation';

test.describe('All application screens (direct navigation)', () => {
  for (const screen of DIRECT_NAV_SCREENS) {
    test(`@${screen.kind} ${screen.state} — ${screen.title}`, async ({ authenticatedPage: page }) => {
      await gotoHash(page, screen.path);
      await expectNoFatalBlank(page);
      await expectScreenLoaded(page, screen.marker, screen.title);
    });
  }
});

test.describe('Detail screens (placeholder ids)', () => {
  for (const screen of ID_SCREENS) {
    test(`@${screen.kind} ${screen.state} mounts host UI`, async ({ authenticatedPage: page }) => {
      await gotoHash(page, screen.path);
      await expectNoFatalBlank(page);
      await expectScreenLoaded(page, screen.marker, screen.title);
    });
  }
});
