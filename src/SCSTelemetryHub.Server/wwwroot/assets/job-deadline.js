import { write } from './dashboard-ui.js';

const storageKey = 'scs-telemetry-hub.wot-deadline';
const externalMarkets = new Set(['external_contracts', 'external_market']);
const jobIdentity = ['job.market', 'cargo.id', 'source.city.id', 'source.company.id',
    'destination.city.id', 'destination.company.id', 'income', 'planned_distance.km'];

export function createJobDeadline(fields, labels, locale, duration, gameTime) {
    const editor = fields['real-deadline-editor'];
    const form = fields['real-deadline-form'];
    const input = fields['real-deadline-input'];
    const resume = fields['real-deadline-resume'];
    const dateTime = new Intl.DateTimeFormat(locale, { day: 'numeric', month: 'short',
        hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
    let active = null;
    let saved;

    function readSaved() {
        try {
            saved = JSON.parse(localStorage.getItem(storageKey));
            if (saved && !Object.hasOwn(saved, 'game')) {
                const [game, session, cursor, ...identity] = JSON.parse(saved.key);
                saved = { key: JSON.stringify([game, ...identity]), game, session, cursor, deadline: saved.deadline };
            }
        } catch {
            // Browser storage is optional. The open page can still keep the timer in memory.
        }
    }

    function save(value) {
        saved = value;
        try {
            if (saved) localStorage.setItem(storageKey, JSON.stringify(saved));
            else localStorage.removeItem(storageKey);
        } catch { }
    }

    function showRealDeadline() {
        if (!active) {
            resume.hidden = true;
            return;
        }
        const matching = saved?.key === active.key && Number.isFinite(saved.deadline);
        const confirmed = matching && saved.session === active.session;
        resume.hidden = !matching || confirmed;
        const deadline = confirmed ? saved.deadline : null;
        const remaining = Number.isFinite(deadline) ? deadline - Date.now() : NaN;
        write(fields.deadline, Number.isFinite(deadline) ? dateTime.format(deadline) : labels.deadlineSeeGame);
        write(fields['deadline-left'], remaining < 0 ? labels.overdue : duration(Math.ceil(remaining / 60_000)));
        fields['deadline-left'].dataset.late = String(remaining < 0);
    }

    form.addEventListener('submit', event => {
        event.preventDefault();
        const match = /^(\d{1,3}):([0-5]\d)$/.exec(input.value.trim());
        if (!match || !active) return;
        const minutes = Number(match[1]) * 60 + Number(match[2]);
        save({ ...active, deadline: Date.now() + minutes * 60_000 });
        input.value = '';
        editor.open = false;
        editor.querySelector('summary').focus();
        showRealDeadline();
    });

    resume.addEventListener('click', () => {
        if (!active || saved?.key !== active.key || !Number.isFinite(saved.deadline)) return;
        save({ ...active, deadline: saved.deadline });
        showRealDeadline();
        editor.querySelector('summary').focus();
    });

    window.addEventListener('storage', event => {
        if (event.key !== storageKey) return;
        readSaved();
        showRealDeadline();
    });
    setInterval(showRealDeadline, 1000);
    readSaved();

    return (activeJob, now, game, sessionId, events, eventSequence) => {
        const job = activeJob?.job;
        const external = externalMarkets.has(job?.['job.market']);
        if (saved?.game === game && saved.session === sessionId && events?.some(event =>
            event.sequence > (saved.cursor ?? 0) && ['job.delivered', 'job.cancelled'].includes(event.id)))
            save(null);

        const next = external ? { key: JSON.stringify([game, ...jobIdentity.map(attribute => job[attribute])]),
            game, session: sessionId, cursor: eventSequence ?? 0 } : null;
        if (next?.key !== active?.key || next?.session !== active?.session) {
            editor.open = false;
            input.value = '';
        }
        active = next;
        editor.hidden = !external;

        const deadline = activeJob?.type !== 'coach' && job?.['delivery.time'] > 0 ? job['delivery.time'] : NaN;
        if (fields['deadline-detail']) fields['deadline-detail'].hidden = !external && !Number.isFinite(deadline);
        write(fields['label-deadline'], labels[external ? 'deadlineReal' : 'deadline']);
        write(fields['label-deadline-left'], labels[external ? 'timeToDeliverReal' : 'timeToDeliver']);
        if (external) {
            showRealDeadline();
            return;
        }

        resume.hidden = true;
        const remaining = deadline - now;
        write(fields.deadline, gameTime(deadline));
        write(fields['deadline-left'], remaining < 0 ? labels.overdue + ' · ' + duration(-remaining) : duration(remaining));
        fields['deadline-left'].dataset.late = String(remaining < 0);
    };
}
