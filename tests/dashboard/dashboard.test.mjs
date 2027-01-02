import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { resolve } from 'node:path';
import { after, before, test } from 'node:test';
import { setTimeout as delay } from 'node:timers/promises';
import { chromium } from 'playwright-core';

let server;
let serverExit;
let origin;
let browser;
let demo;
const serverDirectory = resolve(import.meta.dirname, '../../src/SCSTelemetryHub.Server');

before(async () => {
    server = spawn('dotnet', ['bin/Release/net10.0/SCSTelemetryHub.Server.dll',
        '--urls', 'http://127.0.0.1:0', '--Telemetry:Demo=true', '--Telemetry:StopWithStdin=true'],
    { cwd: serverDirectory, windowsHide: true });
    serverExit = once(server, 'exit');
    let output = '';
    for (const stream of [server.stdout, server.stderr]) stream.on('data', chunk => { output += chunk; });
    origin = await Promise.race([
        (async () => {
            for (let attempt = 0; attempt < 150; attempt++) {
                const address = output.match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/);
                if (address) return address[1];
                await delay(100, undefined, { ref: false });
            }
            throw new Error('Demo server startup timed out.\n' + output);
        })(),
        serverExit.then(() => { throw new Error('Demo server exited.\n' + output); })
    ]);
    demo = await (await fetch(origin + '/api/v1/telemetry')).json();
    assert.equal(demo.simulated, true);
    browser = await chromium.launch({ executablePath: process.env.HUB_CHROMIUM_PATH });
});

after(async () => {
    try {
        await browser?.close();
    } finally {
        if (server && server.exitCode === null && server.pid) {
            server.stdin.end();
            const timer = setTimeout(() => server.kill(), 5000);
            try { await serverExit; } finally { clearTimeout(timer); }
        }
    }
});

test('Dashboards load on phone, tablet and Full HD; the WebSocket closes cleanly', { timeout: 45_000 }, async () => {
    const page = await browser.newPage();
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    try {
        await page.goto(origin + '/dashboards.html');
        assert.equal(await page.locator('.card-grid a').first().getAttribute('href'), '/dashboards/overview.html');
        for (const view of ['overview', 'driving', 'phone', 'trip', 'vehicle', 'events', 'telemetry']) {
            const fullHd = view === 'overview';
            await page.setViewportSize(fullHd ? { width: 1920, height: 1080 } : { width: 390, height: 844 });
            await page.goto(origin + '/dashboards/' + view + '.html');
            await page.waitForFunction(() => document.getElementById('status')?.dataset.state === 'demo');
            assert.equal(await page.locator('h1:not(.sr-only)').count(), 0, view);
            assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false, view);
            if (fullHd) {
                assert.equal(await page.evaluate(() => document.documentElement.scrollHeight > innerHeight), false, view);
            } else {
                await page.setViewportSize({ width: 1024, height: 768 });
                assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth), false, view);
            }
        }
        const closed = await page.evaluate(() => new Promise((resolve, reject) => {
            const socket = new WebSocket('/api/v1/stream');
            const timeout = setTimeout(() => reject(new Error('WebSocket close timed out')), 5000);
            socket.onmessage = () => socket.close(1000);
            socket.onclose = ({ code, wasClean }) => { clearTimeout(timeout); resolve({ code, wasClean }); };
        }));
        assert.deepEqual(closed, { code: 1000, wasClean: true });
        assert.deepEqual(errors, []);
    } finally {
        await page.close();
    }
});

test('A matching World of Trucks job can resume its timer after restart; events stay bounded', { timeout: 35_000 }, async () => {
    const page = await browser.newPage({ viewport: { width: 1024, height: 768 } });
    try {
        const job = { ...demo.sdk.configurations.job, 'job.market': 'external_contracts' };
        let frame = { ...demo, simulated: false, sdk: { ...demo.sdk, sessionStartedUnixMicroseconds: 1,
            configurations: { ...demo.sdk.configurations, job }, events: [], eventSequence: 0 } };
        await page.routeWebSocket('**/api/v1/stream', socket => socket.send(JSON.stringify(frame)));
        await page.route('**/api/v1/telemetry', route => route.fulfill({ json: frame }));
        await page.route('**/api/v1/ui-language', route => route.fulfill({ json: { language: 'nl' } }));
        await page.clock.install({ time: new Date('2026-12-30T12:00:00Z') });
        await page.goto(origin + '/dashboards/trip.html');
        const deadline = page.locator('#deadline-left');
        const resume = page.locator('#real-deadline-resume');
        const editor = page.locator('#real-deadline-editor summary');
        await editor.click();
        await page.locator('#real-deadline-input').fill('2:30');
        await page.locator('#real-deadline-form button').click();
        await page.waitForFunction(() => document.querySelector('#deadline-left').textContent === '2 u 30 min');

        frame = { ...frame, sdk: { ...frame.sdk, sessionStartedUnixMicroseconds: 2, eventSequence: 12,
            events: Array.from({ length: 12 }, (_, index) => ({
                id: 'player.fined', attributes: { 'fine.amount': 100 }, sequence: index + 1
            })) } };
        await page.reload();
        await resume.waitFor();
        assert.equal(await deadline.textContent(), '—');
        await page.clock.fastForward(61_000);
        await resume.click();
        await page.waitForFunction(() => document.querySelector('#deadline-left').textContent === '2 u 29 min');

        await page.goto(origin + '/dashboards/events.html');
        const events = page.locator('#event-readouts li');
        await events.first().waitFor();
        assert.equal(await events.count(), 10);
        assert.equal(await events.first().locator('details').getAttribute('data-sequence'), '12');
        assert.equal(await events.last().locator('details').getAttribute('data-sequence'), '3');

        frame.sdk.events = [{ id: 'job.delivered', attributes: {}, sequence: 13 }];
        frame.sdk.eventSequence = 13;
        await page.goto(origin + '/dashboards/trip.html');
        await editor.waitFor();
        assert.equal(await deadline.textContent(), '—');
        assert.equal(await resume.isVisible(), false);
        assert.equal(await page.evaluate(() => localStorage.getItem('scs-telemetry-hub.wot-deadline')), null);
    } finally {
        await page.close();
    }
});

test('Overview distinguishes the game patch, game telemetry revision and negotiated SDK API', { timeout: 20_000 }, async () => {
    const page = await browser.newPage();
    try {
        await page.route('**/api/v1/ui-language', route => route.fulfill({ json: { language: 'nl' } }));
        let frame = { ...demo, simulated: false, game: 1, gameVersion: '1.62.0.5', sdk: {
            ...demo.sdk, gameVersion: 0x10016, sdkRelease: '1.17', pluginApiVersion: 0x10001,
            apiVersion: 0x10001, expectedGameApiVersion: 0x10016
        } };
        await page.route('**/api/v1/telemetry', route => route.fulfill({ json: frame }));
        await page.routeWebSocket('**/api/v1/stream', socket => socket.send(JSON.stringify(frame)));
        await page.goto(origin + '/dashboards/overview.html');
        const sdk = page.locator('#sdk-versions');
        await sdk.waitFor();
        assert.equal(await page.locator('#game-version').textContent(), '1.62.0.5');
        assert.equal(await page.locator('#game-telemetry-api').textContent(), '1.22');
        assert.match(await sdk.getAttribute('title'), /SCS SDK 1\.17.*gekozen API 1\.01/);

        frame = { ...frame, game: 2, gameVersion: '1.61.0.2', sdk: {
            ...frame.sdk, gameVersion: 0x10008, apiVersion: 0x10000, expectedGameApiVersion: 0x10008
        } };
        await page.reload();
        await sdk.waitFor();
        assert.equal(await page.locator('#game-telemetry-api').textContent(), '1.8');
        assert.match(await sdk.getAttribute('title'), /plugin-API 1\.01.*gekozen API 1\.00/);
    } finally {
        await page.close();
    }
});

test('All views keep unreported telemetry distinct from reported zero and off', { timeout: 40_000 }, async () => {
    const page = await browser.newPage();
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    try {
        const unknown = { ...demo, simulated: false, units: { fahrenheit: true, gallons: true, pounds: true },
            vehicle: { speedKph: null, brake: null, leftIndicator: null },
            sdk: { channels: { 'truck.fuel.amount': null, 'truck.water.temperature': null, 'truck.navigation.time': null } } };
        const zero = { ...unknown, units: {}, vehicle: {
            speedKph: 0, engineRpm: 0, gear: 0, fuelPercent: 0, steering: 0, throttle: 0, brake: 0,
            leftIndicator: false, rightIndicator: false
        }, sdk: { eventSequence: 0, events: [], channels: {
            'truck.fuel.range': 0, 'truck.fuel.amount': 0, 'truck.fuel.consumption.average': 0,
            'truck.navigation.distance': 0, 'truck.navigation.time': 0, 'truck.water.temperature': 0,
            'truck.brake.parking': false, 'truck.lift_axle.indicator': false
        }, configurations: { job: {}, truck: { 'rpm.limit': 2500 } } } };
        let frame = unknown;
        let stream;
        await page.routeWebSocket('**/api/v1/stream', socket => {
            stream = socket;
            socket.send(JSON.stringify(frame));
        });
        await page.route('**/api/v1/telemetry', route => route.fulfill({ json: frame }));
        await page.route('**/api/v1/ui-language', route => route.fulfill({ json: { language: 'nl' } }));
        async function expectValues(values) {
            for (const [id, text] of Object.entries(values)) {
                await page.waitForFunction(([id, text]) => document.getElementById(id)?.textContent === text, [id, text]);
            }
        }
        const expectations = {
            overview: { speed: '0', rpm: '0 rpm', gear: 'N', fuel: '0%', range: '0 km',
                consumption: '0 L/100 km', coolant: '0 °C', 'lift-axle': 'Uit', 'event-sequence': '0' },
            driving: { speed: '0', rpm: '0 rpm', gear: 'N', fuel: '0%', range: '0 km', distance: '0 km' },
            phone: { speed: '0', rpm: '0 rpm', gear: 'N', fuel: '0%', distance: '0 km' },
            trip: { range: '0 km', distance: '0 km', duration: '0 min' },
            vehicle: { coolant: '0 °C', 'lift-axle': 'Uit' },
            events: { 'event-sequence': '0' },
            telemetry: { speed: '0 km/h', rpm: '0 rpm', gear: '0', fuel: '0%', steering: '0%',
                throttle: '0%', brake: '0%', left: 'Uit', right: 'Uit' }
        };
        for (const [view, values] of Object.entries(expectations)) {
            frame = unknown;
            await page.goto(origin + '/dashboards/' + view + '.html');
            await page.waitForFunction(() => document.getElementById('status')?.dataset.state === 'live');
            const dashes = Object.fromEntries(Object.keys(values).map(id => [id, '—']));
            await expectValues(dashes);
            const hasArrows = ['overview', 'driving', 'phone'].includes(view);
            const hasParking = ['overview', 'driving', 'vehicle'].includes(view);
            if (hasArrows) assert.equal(await page.locator('#left').isVisible(), false, view);
            if (hasParking) assert.equal(await page.locator('#signal-parking').isVisible(), false, view);

            frame = zero;
            stream.send(JSON.stringify(frame));
            await expectValues(values);
            if (hasArrows) {
                assert.equal(await page.locator('#left').isVisible(), true, view);
                assert.equal(await page.locator('#left').getAttribute('data-on'), 'false', view);
            }
            if (hasParking) {
                assert.equal(await page.locator('#signal-parking').isVisible(), true, view);
                assert.equal(await page.locator('#signal-parking').getAttribute('data-on'), 'false', view);
            }

            frame = unknown;
            stream.send(JSON.stringify(frame));
            await expectValues(dashes);
        }
        assert.deepEqual(errors, []);
    } finally {
        await page.close();
    }
});
