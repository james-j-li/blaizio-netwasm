// The scheduler page builds its schedule around "today" and opens on "now", so what is on screen
// (which bars, how many overlap, where the now line is) changes with the day of the week and the hour.
// The browser checks pin the page's clock to one moment so they see the same schedule on every run.
// Only Date is pinned: timers, animation frames and performance.now() keep running. Not for site.mjs:
// the plot page streams live data by the clock.
export const FIXED_NOW = '2026-12-09T06:00:00Z'; // a Wednesday morning, UTC

export const pinClock = (browser, at = FIXED_NOW) => {
  const when = new Date(at);
  const newContext = browser.newContext.bind(browser);
  const newPage = browser.newPage.bind(browser);
  browser.newContext = async (options = {}) => {
    const context = await newContext({ timezoneId: 'UTC', ...options });
    await context.clock.setFixedTime(when);
    return context;
  };
  browser.newPage = async (options = {}) => {
    const page = await newPage({ timezoneId: 'UTC', ...options });
    await page.clock.setFixedTime(when);
    return page;
  };
  return browser;
};
