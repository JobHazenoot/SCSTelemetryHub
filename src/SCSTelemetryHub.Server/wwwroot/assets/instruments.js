import { write } from './dashboard-ui.js';

export function renderSignal(indicator, value, labels, label) {
    const known = typeof value === 'boolean';
    indicator.dataset.known = String(known);
    indicator.dataset.on = String(value === true);
    const status = labels[known ? (value ? 'on' : 'off') : 'unknown'];
    const description = `${label} · ${status}`;
    if (indicator.title !== description) {
        indicator.title = description;
        indicator.setAttribute('aria-label', description);
    }
}

export function renderInstruments(fields, sample, labels, number) {
    const { speed, limit, speedUnit, gear, rpm, rpmLimit, left, right } = sample;
    write(fields.speed, number(speed));
    write(fields['speed-unit'], speedUnit);
    write(fields.limit, number(limit));
    write(fields['limit-unit'], speedUnit);
    fields.speed.dataset.over = String(speed > limit + 1);
    write(fields.gear, gear === 0 ? 'N' : gear < 0 ? 'R' + number(-gear) : number(gear));
    renderSignal(fields.left, left, labels, labels.left);
    renderSignal(fields.right, right, labels, labels.right);

    const maximum = Number.isFinite(rpmLimit) && rpmLimit > 0 ? rpmLimit : 2500;
    const available = Number.isFinite(rpm);
    const position = available ? Math.min(1, Math.max(0, rpm / maximum)) : 0;
    fields.gauge.style.setProperty('--angle', `${260 * position}deg`);
    fields.gauge.dataset.available = String(available);
    write(fields.rpm, available ? number(rpm) + ' rpm' : '—');
    write(fields['rpm-limit'], number(maximum));
}
