import { connectExample, missing } from './example-dashboard.js';

function activeJob(configs) {
    for (const [type, key] of [['freight', 'job'], ['car', 'car_job'], ['coach', 'bus_job']]) {
        const job = configs[key];
        if (job && Object.keys(job).length > 0) return { type, job };
    }
    return null;
}

await connectExample(({
    fields, labels, simulated, money, ats, vehicle, channels, configs, number, withUnit, distance, duration, gameTime,
    routeActive, routeMeters, routeSeconds, set
}) => {
    const trip = activeJob(configs);
    const now = channels['game.time'];
    const rest = channels['rest.stop'];
    set('profile', vehicle ? (ats ? 'ATS' : 'ETS2') : '');
    set('distance', routeActive ? distance(routeMeters / 1000) : missing);
    set('duration', routeActive ? duration(routeSeconds / 60) : missing);
    set('arrival', routeActive && Number.isFinite(now) && Number.isFinite(routeSeconds) && routeSeconds >= 0
        ? gameTime(now + Math.round(routeSeconds / 60)) : missing);
    set('clock', gameTime(now));
    set('rest', Number.isFinite(rest) ? duration(Math.max(0, rest)) : missing);
    set('fuel', Number.isFinite(vehicle?.fuelPercent) ? number(vehicle.fuelPercent) + '%' : missing);
    set('range', distance(channels['truck.fuel.range']));

    fields['no-job'].hidden = Boolean(trip);
    fields['job-details'].hidden = !trip;
    fields['deadline-detail'].hidden = true;
    fields['destination-company'].hidden = true;
    set('job-kind', trip ? labels[trip.type] : '');
    set('destination', routeActive ? labels.activeRoute : labels.noRoute);
    if (!trip) return;

    const { type, job } = trip;
    const coach = type === 'coach';
    const stage = job['bus.stages.current'];
    const stageCount = job['bus.stages.count'];
    const currentStage = Number.isInteger(stage) && Number.isInteger(stageCount) && stage >= 0 && stage < stageCount;
    set('origin', (coach ? job['source_stop.name']?.[stage] : job['source.city']) || missing);
    const destination = coach ? job['destination_stop.name']?.[stage] : job['destination.city'];
    if (destination) set('destination', destination);
    for (const [id, key] of [['origin-company', 'source.company'], ['destination-company', 'destination.company']]) {
        fields[id].hidden = coach || !job[key];
        set(id, fields[id].hidden ? '' : job[key]);
    }

    fields['stage-detail'].hidden = !coach || !currentStage;
    set('stage', currentStage ? `${number(stage + 1)} / ${number(stageCount)}` : missing);
    fields['cargo-detail'].hidden = coach;
    fields['mass-detail'].hidden = type !== 'freight';
    fields['damage-detail'].hidden = type !== 'freight';
    set('cargo', simulated && job['cargo.id'] === 'steel_coils' ? labels.demoCargo : job.cargo || missing);
    const mass = job['cargo.mass'];
    set('mass', Number.isFinite(mass) ? withUnit(ats ? mass * 2.20462262 : mass, ats ? 'lb' : 'kg') : missing);
    const damage = channels['job.cargo.damage'];
    set('damage', Number.isFinite(damage) ? number(damage * 100) + '%' : missing);
    set('reward', money(job.income));
    set('planned', distance(job['planned_distance.km']));

    const deadline = job['delivery.time'];
    if (!coach && Number.isFinite(deadline) && deadline > 0) {
        fields['deadline-detail'].hidden = false;
        const remaining = deadline - now;
        fields['deadline-left'].dataset.late = String(remaining < 0);
        set('deadline', gameTime(deadline));
        set('deadline-left', remaining < 0 ? labels.overdue + ' · ' + duration(-remaining) : duration(remaining));
    }
});
