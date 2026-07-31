/**
 * Fallback only when scripts/ng8/main.js failed to load (404 / network).
 * Do NOT race the Angular UpgradeModule bootstrap — that caused a white screen.
 */
(function (window, angular) {
  'use strict';

  if (!window.ACIP_NG8_LOAD_FAILED) {
    return;
  }

  console.warn(
    '[ACIP] ng8 bundle failed to load — bootstrapping AngularJS only.'
  );

  angular.element(document).ready(function () {
    try {
      angular.bootstrap(document.body, ['apexApp'], { strictDi: false });
      window.ACIP_AJ_ONLY = true;
    } catch (e) {
      if (!(e && String(e.message || e).indexOf('btstrpd') > -1)) {
        console.error('[ACIP] AngularJS fallback bootstrap failed', e);
      }
    }
  });
})(window, window.angular);
