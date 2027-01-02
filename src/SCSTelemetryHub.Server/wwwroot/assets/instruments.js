import { write } from './dashboard-ui.js';

const speedLimits = new WeakMap();

export function renderSpeedLimit(fields, value, unit, number, game) {
    const sign = fields.limit.closest('.sign');
    const displayed = number(value);
    write(fields.limit, displayed);
    write(fields['limit-unit'], unit);

    let previous = speedLimits.get(sign);
    if (!previous || previous.game !== game || previous.unit !== unit) {
        clearTimeout(previous?.timer);
        sign.classList.remove('limit-changed');
        previous = { game, unit };
        speedLimits.set(sign, previous);
    }

    if (!Number.isFinite(value)) {
        clearTimeout(previous.timer);
        sign.classList.remove('limit-changed');
        return;
    }

    if (previous.displayed !== undefined && previous.displayed !== displayed) {
        clearTimeout(previous.timer);
        sign.classList.remove('limit-changed');
        // Restart the animation if another limit arrives while it is still running.
        void sign.offsetWidth;
        sign.classList.add('limit-changed');
        previous.timer = setTimeout(() => sign.classList.remove('limit-changed'), 3000);
    }
    previous.displayed = displayed;
}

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

export function formatGear(gear, number) {
    if (!Number.isInteger(gear)) return number(NaN);
    return gear === 0 ? 'N' : gear < 0 ? 'R' + number(-gear) : number(gear);
}

export function renderInstruments(fields, sample, labels, number) {
    const { game, speed, limit, speedUnit, gear, rpm, rpmLimit, left, right } = sample;
    write(fields.speed, number(speed));
    write(fields['speed-unit'], speedUnit);
    renderSpeedLimit(fields, limit, speedUnit, number, game);
    fields.speed.dataset.over = String(speed > limit + 1);
    write(fields.gear, formatGear(gear, number));
    renderSignal(fields.left, left, labels, labels.left);
    renderSignal(fields.right, right, labels, labels.right);

    const knownLimit = Number.isFinite(rpmLimit) && rpmLimit > 0;
    const available = Number.isFinite(rpm);
    const position = available && knownLimit ? Math.min(1, Math.max(0, rpm / rpmLimit)) : 0;
    fields.gauge.style.setProperty('--angle', `${260 * position}deg`);
    fields.gauge.dataset.available = String(available && knownLimit);
    write(fields.rpm, available ? number(rpm) + ' rpm' : '—');
    write(fields['rpm-limit'], number(knownLimit ? rpmLimit : NaN));
}
