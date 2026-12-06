// End-to-end check of the published web app: every game played through at phone, tablet and desktop size.
// Usage: dotnet publish src/Scoresheets.Web -c Release -o out
//        (cd out/wwwroot && python3 -m http.server 8765) &
//        node tests/e2e/e2e.js <screenshot-folder> [base-url]
// Needs Playwright (require('playwright')). Deep links don't work on a plain static server, so it navigates in-app.
const { chromium } = require('playwright');
const out = process.argv[2] || 'shots';
const base = process.argv[3] || 'http://localhost:8765/';
const only = process.env.SIZES ? process.env.SIZES.split(',') : null;
const sizes = [[390, 844, 'phone'], [820, 1180, 'tablet'], [1440, 900, 'desktop']].filter(s => !only || only.includes(s[2]));
const assert = (c, m) => { if (!c) throw new Error('ASSERT: ' + m); };
// Page colour (GamePalette.Paper) per game, and the neutral one on home.
const paper = { 'Flip 7': '#FFF4F1', 'Take 5': '#FFF8EC', 'Slingz': '#F7F4FF', 'Wizard': '#F2F6FD', home: '#FAF7F2' };
const darkPaper = { 'Flip 7': '#1F1618', 'Take 5': '#13201B', 'Slingz': '#19152A', 'Wizard': '#121A2B', home: '#171B26' };
const rgb = hex => `rgb(${[1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16)).join(', ')})`;
require('fs').mkdirSync(out, { recursive: true });

(async () => {
  const browser = await chromium.launch();
  for (const [w, h, name] of sizes) {
    const ctx = await browser.newContext({ viewport: { width: w, height: h }, deviceScaleFactor: 1, locale: 'en-GB' });
    const page = await ctx.newPage();
    const errors = [];
    page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
    page.on('pageerror', e => errors.push(e.message));
    page.on('console', m => { if (m.type() === 'error' && process.env.DEBUG) console.log('ERR at', page.url(), m.text().slice(0, 120)); });
    const shot = f => page.screenshot({ path: `${out}/${name}-${f}.png`, fullPage: true });
    /** Waits for the colour transition, then checks the page background. */
    const checkPaper = async key => {
      const want = rgb(paper[key]);
      await page.waitForFunction(w => getComputedStyle(document.querySelector('.app')).backgroundColor === w, want, { timeout: 5000 })
        .catch(() => {});
      const got = await page.evaluate(() => getComputedStyle(document.querySelector('.app')).backgroundColor);
      assert(got === want, `${key}: page colour ${got}, expected ${want}`);
    };
    const body = async () => (await page.locator('body').innerText()).toLowerCase();
    const has = async s => (await body()).includes(s.toLowerCase());
    const save = () => page.locator('.footer .btn').last().click();
    const home = async () => { await page.goto(base); await page.locator('.games').waitFor(); await checkPaper('home'); };

    const startGame = async (game, players, target) => {
      await page.locator('.game-tile', { hasText: game }).click();
      const dialog = page.locator('.dialog .btn', { hasText: 'New session' });
      if (await dialog.count()) await dialog.click();
      await page.locator('.add input').waitFor();
      for (const n of players) { await page.locator('.add input').fill(n); await page.keyboard.press('Enter'); }
      if (target?.own) {
        // Own limit: a value out of range is refused, a valid one is explained
        await page.locator('.seg button', { hasText: 'Own' }).click();
        const own = page.locator('.add.custom input');
        await own.fill(String(target.bad));
        assert(await page.locator('.footer .btn').isDisabled(), `${game}: start disabled for ${target.bad}`);
        assert(await has(`from ${target.min} to ${target.max}`), `${game}: own range shown`);
        await own.fill(String(target.own));
        assert(await has(`reaches ${target.own}.`), `${game}: own limit explained`);
      } else if (target) await page.locator('.seg button', { hasText: String(target) }).click();
      await shot(`${game}-setup`);
      await checkPaper(game);
      await page.locator('.footer .btn').click();
      await page.locator('.entry').first().waitFor();
      await checkPaper(game);
    };
    /** Fills one value per shown field per player, in order; 'q' taps the quick button. */
    const fill = async values => {
      const fields = page.locator('.entry .field');
      for (let i = 0; i < values.length; i++) {
        if (values[i] === 'q') await page.locator('.entry .cleanbtn').nth(i).click();
        else await fields.nth(i).fill(String(values[i]));
      }
    };
    const round = async values => {
      await page.locator('.entry').first().waitFor();
      await fill(values);
      await save();
      await page.locator('.rank, .winner').first().waitFor();
      if (await page.locator('.winner').count()) return true;
      return false;
    };
    const nextRound = async () => { await page.locator('.footer .btn').click(); await page.locator('.entry').first().waitFor(); };
    const error = async () => (await page.locator('.note.warn').innerText()).toLowerCase();

    await page.goto(base);
    await page.locator('.games').waitFor();
    assert(await page.locator('.game-tile').count() === 4, 'four games');
    await checkPaper('home');
    await shot('home-empty');
    if (w >= 1000) {
      const sh = await page.evaluate(() => document.documentElement.scrollHeight - innerHeight);
      assert(sh <= 0, `home fits but scrolls ${sh}px`);
    }
    await page.locator('.lang button', { hasText: 'NL' }).click();
    assert(await has('Begin een spel'), 'NL home');
    await page.locator('.lang button', { hasText: 'EN' }).click();
    assert(await has('Start a game'), 'EN home');

    // ---- Take 5: lowest wins at 66, clean button, round total limit
    await startGame('Take 5', ['Anna', 'Ben', 'Cleo'], 66);
    await fill([5, 10, 'q']);
    assert(await page.locator('.entry .cleanbtn.on').count() === 1, 'take5 quick on');
    await shot('Take 5-round');
    await save();
    await page.locator('.rank').first().waitFor();
    assert((await page.locator('.rank .nm').first().innerText()).startsWith('Cleo'), 'take5: lowest first');
    await nextRound();
    await fill([172, 0, 0]); await save();
    assert((await error()).includes('0 to 171'), 'take5: 172 rejected');
    await fill([100, 72, 0]); await save();
    assert((await error()).includes('adds up to 172'), 'take5: round total rejected');
    await fill([20, 8, 3]); await save();
    await page.locator('.insights').waitFor();
    assert(await has('away from 66'), 'take5: away text');
    await shot('Take 5-standings');
    await nextRound();
    assert(await round([45, 0, 1]), 'take5 finished'); // Anna 70
    assert((await page.locator('.winner .name').innerText()).startsWith('Cleo'), 'take5: Cleo (4) wins');
    await shot('Take 5-result');
    await page.locator('.footer .btn', { hasText: 'Next game' }).click();
    assert(!(await round([66, 0, 5])) === false, 'take5 game 2 finished');
    await page.locator('.footer a.btn', { hasText: 'Session' }).click();
    await page.locator('.stats').waitFor();
    assert(await has('Clean %'), 'take5 session rate');
    await shot('Take 5-session');
    await home();

    // ---- Flip 7: highest wins at 200, Bust button, tie plays on
    await startGame('Flip 7', ['Anna', 'Ben', 'Cleo'], 200);
    await fill(['q', 120, 40]);
    await save();
    await page.locator('.rank').first().waitFor();
    assert((await page.locator('.rank .nm').first().innerText()).startsWith('Ben'), 'flip7: highest first');
    assert(await has('needs 80 more to reach 200'), 'flip7: needs more');
    await shot('Flip 7-standings');
    await nextRound();
    await fill([172, 0, 0]); await save();
    assert((await error()).includes('0 to 171'), 'flip7: 172 rejected');
    await fill([80, 80, 10]); await save();             // Anna 80, Ben 200, Cleo 50: Ben reaches 200 alone
    await page.locator('.winner').waitFor();
    assert((await page.locator('.winner .name').innerText()).startsWith('Ben'), 'flip7: Ben wins');
    await shot('Flip 7-result');
    await home();

    // ---- Slingz: lowest wins at an own limit of 25, "out" button; then 30 from game 2 via Settings
    await startGame('Slingz', ['Anna', 'Ben'], { own: 25, bad: 5, min: 10, max: 200 });
    await fill(['q', 12]);
    assert(await has('out'), 'slingz quick label');
    await save();
    await page.locator('.rank').first().waitFor();
    assert(await has('away from 25'), 'slingz: own limit in standings');
    await nextRound();
    await fill([51, 0]); await save();
    assert((await error()).includes('0 to 50'), 'slingz: 51 rejected');
    await fill([10, 30]); await save();                 // Ben 42
    await page.locator('.winner').waitFor();
    assert((await page.locator('.winner .name').innerText()).startsWith('Anna'), 'slingz: Anna wins');
    assert(await has('bolts'), 'slingz unit');
    await shot('Slingz-result');
    await page.locator('.links a', { hasText: 'Change settings' }).click();
    await page.locator('.seg').waitFor();
    assert(await has('apply from game 2'), 'settings: applies from game 2');
    assert(await page.locator('.add.custom input').inputValue() === '25', 'settings: own 25 prefilled');
    await checkPaper('Slingz');
    await page.locator('.seg button', { hasText: '30' }).click();
    await shot('Slingz-settings');
    await page.locator('.footer .btn', { hasText: 'Save' }).click();
    await page.locator('.winner').waitFor();
    await page.locator('.footer .btn', { hasText: 'Next game' }).click();
    await page.locator('.entry').first().waitFor();
    await fill([5, 'q']); await save();
    await page.locator('.rank').first().waitFor();
    assert(await has('away from 30'), 'slingz game 2: new limit');
    await page.goto(base); await page.locator('.games').waitFor();
    await page.locator('.current-head', { hasText: 'Slingz' }).click();
    await page.locator('.list-row').first().waitFor();
    assert(await has('to 30') && await has('to 25'), 'session: limit per game');
    await shot('Slingz-session');
    await home();

    // ---- Wizard: bids, then tricks; fixed rounds; negative totals
    await startGame('Wizard', ['Anna', 'Ben', 'Cleo'], null);
    for (let n = 1; n <= 20; n++) {
      // bids: Anna bids n, Ben 1 (or 0), Cleo 0
      await page.locator('.note.status').waitFor();
      await fill([n, n === 1 ? 0 : 1, 0]);
      if (n === 1) {
        assert(await has('Bids add up to 1 of 1'), 'wizard bid status');
        await shot('Wizard-bids');
      }
      await save();
      await page.locator('.fieldbox .flabel', { hasText: 'tricks' }).first().waitFor();
      if (n === 2) {
        // bids survive a reload (navigate home and continue)
        await home();
        await page.locator('.card.current .btn').first().click();
        await page.locator('.fieldbox .flabel', { hasText: 'tricks' }).first().waitFor();
        assert(await has('bid 2'), 'wizard: bids kept');
        await fill([n, 1, 0]); await save();
        assert((await error()).includes('add up to 3'), 'wizard: tricks must add up');
      }
      await fill([n, 0, 0]);
      if (n === 1) await shot('Wizard-tricks');
      await save();
      await page.locator('.rank, .winner').first().waitFor();
      if (n < 20) await nextRound();
    }
    await page.locator('.winner').waitFor();
    assert((await page.locator('.winner .name').innerText()).startsWith('Anna'), 'wizard: Anna wins');
    const benTotal = await page.locator('.final', { hasText: 'Ben' }).locator('.s').innerText();
    assert(benTotal === '-170', 'wizard: Ben -170, got ' + benTotal);
    await shot('Wizard-result');

    // ---- reload keeps everything
    await page.goto(base);
    await page.locator('.games').waitFor();
    assert(await page.locator('.card.current').count() === 4, 'four running sessions after reload');
    await shot('home-full');

    assert(errors.length === 0, 'console errors: ' + errors.join(' | '));
    console.log(name, 'ok');
    await ctx.close();
  }
  // ---- Dark mode: follows the device by default; the switch on home overrides it and is remembered.
  if (!only || only.includes('dark')) {
    const ctx = await browser.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 1, locale: 'en-GB', colorScheme: 'dark' });
    const page = await ctx.newPage();
    const errors = [];
    page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
    page.on('pageerror', e => errors.push(e.message));
    const bg = () => page.evaluate(() => getComputedStyle(document.querySelector('.app')).backgroundColor);
    const expectBg = async (hex, what) => {
      const want = rgb(hex);
      await page.waitForFunction(w => getComputedStyle(document.querySelector('.app')).backgroundColor === w, want, { timeout: 5000 }).catch(() => {});
      const got = await bg();
      assert(got === want, `dark: ${what}: ${got}, expected ${want}`);
    };
    const mode = label => page.locator('.lang.mode button[aria-label="' + label + '"]').click();
    await page.goto(base);
    await page.locator('.games').waitFor();
    await expectBg(darkPaper.home, 'home follows the device');
    await page.screenshot({ path: `${out}/dark-home.png`, fullPage: true });

    const games = [
      ['Flip 7', ['Anna', 'Ben', 'Cleo'], [['q', 120, 40], [30, 25, 60]]],
      ['Take 5', ['Anna', 'Ben', 'Cleo'], [[5, 10, 'q'], [20, 8, 3]]],
      ['Slingz', ['Anna', 'Ben'], [['q', 12], [6, 'q']]],
    ];
    for (const [game, players, rounds] of games) {
      await page.goto(base); await page.locator('.games').waitFor();
      await page.locator('.game-tile', { hasText: game }).click();
      await page.locator('.add input').waitFor();
      for (const n of players) { await page.locator('.add input').fill(n); await page.keyboard.press('Enter'); }
      await expectBg(darkPaper[game], game + ' setup');
      await page.locator('.footer .btn').click();
      for (let r = 0; r < rounds.length; r++) {
        await page.locator('.entry').first().waitFor();
        for (let i = 0; i < rounds[r].length; i++) {
          if (rounds[r][i] === 'q') await page.locator('.entry .cleanbtn').nth(i).click();
          else await page.locator('.entry .field').nth(i).fill(String(rounds[r][i]));
        }
        await page.locator('.footer .btn').last().click();
        await page.locator('.rank').first().waitFor();
        if (r < rounds.length - 1) await page.locator('.footer .btn').click();
      }
      await expectBg(darkPaper[game], game + ' standings');
      await page.screenshot({ path: `${out}/dark-${game}-standings.png`, fullPage: true });
    }
    // Wizard: bids and tricks for two rounds.
    await page.goto(base); await page.locator('.games').waitFor();
    await page.locator('.game-tile', { hasText: 'Wizard' }).click();
    await page.locator('.add input').waitFor();
    for (const n of ['Anna', 'Ben', 'Cleo']) { await page.locator('.add input').fill(n); await page.keyboard.press('Enter'); }
    await page.locator('.footer .btn').click();
    for (const [bids, tricks] of [[[1, 0, 0], [1, 0, 0]], [[1, 1, 1], [0, 2, 0]]]) {
      await page.locator('.note.status').waitFor();
      for (let i = 0; i < 3; i++) await page.locator('.entry .field').nth(i).fill(String(bids[i]));
      await page.locator('.footer .btn').last().click();
      await page.locator('.fieldbox .flabel', { hasText: 'tricks' }).first().waitFor();
      for (let i = 0; i < 3; i++) await page.locator('.entry .field').nth(i).fill(String(tricks[i]));
      await page.locator('.footer .btn').last().click();
      await page.locator('.rank').first().waitFor();
      if (bids[0] === 1 && bids[1] === 0) await page.locator('.footer .btn').click();
    }
    await expectBg(darkPaper.Wizard, 'Wizard standings');
    await page.screenshot({ path: `${out}/dark-Wizard-standings.png`, fullPage: true });

    // The switch: light overrides the device and survives a reload; auto follows the device again.
    await page.goto(base); await page.locator('.games').waitFor();
    await mode('Light');
    await expectBg(paper.home, 'light chosen');
    await page.reload(); await page.locator('.games').waitFor();
    await expectBg(paper.home, 'light kept after reload');
    assert(await page.evaluate(() => document.documentElement.dataset.theme) === 'light', 'data-theme light');
    await mode('Dark');
    await expectBg(darkPaper.home, 'dark chosen');
    await mode('Follow device');
    await expectBg(darkPaper.home, 'auto follows the dark device');
    await page.emulateMedia({ colorScheme: 'light' });
    await expectBg(paper.home, 'auto follows the device when it turns light');

    assert(errors.length === 0, 'dark: console errors: ' + errors.join(' | '));
    console.log('dark ok');
    await ctx.close();
  }
  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });
