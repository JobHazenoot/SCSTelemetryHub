const panels = {
    instruments: `
    <section class="panel instrument-panel">
        <div class="panel-heading"><h2 data-text="speed">Speed</h2><span id="instrument-profile" class="game-profile"></span></div>
        <div class="speed-layout">
            <div class="speed-cluster">
                <div class="gauge" id="gauge">
                    <span class="gauge-marker" aria-hidden="true"></span>
                    <div class="gauge-face">
                        <strong class="speed-value digits" id="speed">—</strong>
                        <span class="speed-unit" id="speed-unit">km/h</span>
                        <dl class="measure gauge-gear">
                            <dt class="sr-only" data-text="gear">Gear</dt>
                            <dd class="digits" id="gear">—</dd>
                        </dl>
                    </div>
                    <div class="gauge-scale digits" aria-hidden="true"><span>0</span><span id="rpm-limit">—</span></div>
                    <span class="gauge-rpm digits" id="rpm">—</span>
                </div>
                <div class="instrument-strip">
                    <span class="indicator" role="img" id="left" data-label="left" aria-label="Left indicator">◀</span>
                    <span class="fuel-pump" aria-hidden="true"></span>
                    <label class="sr-only" for="fuel-meter" data-text="fuel">Fuel</label>
                    <progress class="meter segmented-meter" id="fuel-meter" max="100" data-known="false" aria-hidden="true"></progress>
                    <strong class="digits" id="fuel">—</strong>
                    <span class="indicator" role="img" id="right" data-label="right" aria-label="Right indicator">▶</span>
                </div>
                <div class="instrument-range">
                    <span class="measure-label" data-text="range">Range</span>
                    <strong class="digits" id="range">—</strong>
                </div>
            </div>
            <div class="speed-aside">
                <div class="sign" role="group" data-label="limit" aria-label="Speed limit">
                    <b class="digits" id="limit">—</b><span id="limit-unit">km/h</span>
                </div>
                <div class="instrument-cruise-slot">
                    <div class="instrument-cruise" id="cruise-readout" hidden>
                        <span class="signal-icon signal-cruise" id="cruise-icon" role="img"></span>
                        <strong class="digits" id="cruise"></strong>
                    </div>
                </div>
            </div>
        </div>
        <ul class="signals" id="signal-readouts" data-label="signals" aria-label="Signals and warnings"></ul>
    </section>
    `,
    tanks: `
    <section class="panel overview-panel">
        <h2 data-text="tanks">Tanks and consumption</h2>
        <dl id="tank-readouts"></dl>
    </section>
    `,
    axles: `
    <section class="panel overview-panel">
        <h2 data-text="axles">Wheels and axles</h2>
        <dl id="axle-readouts"></dl>
    </section>
    `,
    systems: `
    <section class="panel overview-panel">
        <h2 data-text="systems">Vehicle systems</h2>
        <dl id="system-readouts"></dl>
    </section>
    `,
    route: `
    <section class="panel overview-panel">
        <h2 data-text="route">Route</h2>
        <p id="route-destination" class="overview-destination">—</p>
        <p class="overview-company" id="destination-company" hidden></p>
        <dl id="route-readouts"></dl>
    </section>
    `,
    job: `
    <section class="panel overview-panel">
        <h2 data-text="currentJob">Current job</h2>
        <p id="job-name" class="overview-destination">—</p>
        <dl id="job-readouts"></dl>
        <dl id="bus-readouts" hidden></dl>
        <button class="view-button real-deadline-resume" id="real-deadline-resume" type="button" data-text="resumeRealDeadline" hidden>Same contract? Resume saved timer</button>
        <details class="real-deadline-editor" id="real-deadline-editor" hidden>
            <summary data-text="setRealDeadline">World of Trucks · Set time left</summary>
            <form id="real-deadline-form">
                <label for="real-deadline-input" data-text="realDeadlineInput">Time left shown in the game (hh:mm)</label>
                <input id="real-deadline-input" type="text" required pattern="[0-9]{1,3}:[0-5][0-9]" placeholder="2:30" autocomplete="off">
                <button type="submit" class="view-button" data-text="applyRealDeadline">Start timer</button>
            </form>
        </details>
    </section>
    `,
    vehicle: `
    <section class="panel overview-panel">
        <h2 data-text="vehicle">Vehicle</h2>
        <p id="vehicle-name" class="overview-destination">—</p>
        <dl id="vehicle-readouts"></dl>
    </section>
    `,
    condition: `
    <section class="panel overview-panel overview-condition">
        <h2 data-text="condition">Wear and damage</h2>
        <h3 data-text="wear">Vehicle wear</h3>
        <dl id="wear-readouts"></dl>
        <h3 data-text="firstTrailerWear">First trailer wear</h3>
        <dl id="trailer-readouts"></dl>
        <h3 data-text="damageHeading">Damage</h3>
        <dl id="damage-readouts"></dl>
    </section>
    `,
    events: `
    <section class="panel overview-panel" aria-labelledby="events-title">
        <h2 class="overview-events-heading">
            <span id="events-title" data-text="recentEvents">Recent game events</span>
            <span class="overview-event-count digits">
                <span class="sr-only" data-text="eventSequence">Latest event number</span>
                <span id="event-sequence">—</span>
            </span>
        </h2>
        <p id="events-empty" class="overview-events-empty" data-text="noEventData">Event data unavailable</p>
        <ul id="event-readouts" class="overview-event-list" hidden></ul>
    </section>
    `,
    signals: `<section class="panel overview-panel"><h2 data-text="signals">Signals and warnings</h2>
        <ul class="signals" id="signal-readouts" data-label="signals" aria-label="Signals and warnings"></ul>
    </section>`,
    tripFuel: `<section class="panel overview-panel"><h2 data-text="fuel">Fuel</h2><dl id="trip-fuel-readouts"></dl></section>`
};

export function mountPanels() {
    const template = document.createElement('template');
    for (const placeholder of document.querySelectorAll('[data-panel]')) {
        template.innerHTML = panels[placeholder.dataset.panel].trim();
        placeholder.replaceWith(template.content.firstElementChild);
    }
}
