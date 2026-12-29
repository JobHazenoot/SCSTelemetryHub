const translations = {
    en: {
        dashboards: 'Dashboards', choose: 'Choose a dashboard', chooserTitle: 'SCS Telemetry Hub · Dashboards',
        chooseHelp: 'Open a different dashboard on each screen. They all show the same telemetry session.',
        driving: 'Driving dashboard', drivingText: 'Speed, gear and vehicle status alongside your route and fuel.',
        monitor: 'Telemetry monitor', monitorText: 'A compact view of the individual values for testing a connection or developing a dashboard.',
        openDriving: 'Open driving dashboard', openMonitor: 'Open telemetry monitor',
        phone: 'Compact driving view', phoneTitle: 'SCS Telemetry Hub · Compact driving view',
        phoneText: 'Large speed and gear readouts with fuel and the speed limit, sized for a phone.',
        openPhone: 'Open compact view',
        trip: 'Trip and job overview', tripTitle: 'SCS Telemetry Hub · Trip and job overview',
        tripText: 'Route distance, time remaining and current job details side by side for a tablet.',
        openTrip: 'Open trip overview',
        tripStatus: 'Trip status', currentJob: 'Current job', noJob: 'No active job', origin: 'Departure',
        destination: 'Destination', cargo: 'Cargo', cargoMass: 'Cargo weight', cargoDamage: 'Cargo damage',
        reward: 'Expected income', overdue: 'Overdue',
        plannedDistance: 'Planned distance', rest: 'Next rest',
        freight: 'Freight', car: 'Car delivery', coach: 'Coach service', stage: 'Stage', demoCargo: 'Steel coils',
        checking: 'Connecting…', offline: 'Server unavailable', waiting: 'Waiting for the game',
        noVehicle: 'Load a vehicle in the game', paused: 'Paused', demo: 'Demo mode', live: 'Live',
        route: 'Route', noRoute: 'No route information', activeRoute: 'Active route', jobDestination: 'Job destination',
        distance: 'Distance left', travelTime: 'Time left',
        speed: 'Speed', engine: 'Engine speed', gear: 'Gear', fuel: 'Fuel', range: 'Range',
        vehicle: 'Vehicle', lights: 'Low beam', highBeam: 'High beam', parking: 'Parking brake', cruise: 'Cruise',
        hazard: 'Hazard lights', airWarning: 'Low brake air', unknown: 'Unavailable',
        engineBrake: 'Engine brake', retarder: 'Retarder',
        beacon: 'Beacon lights', differentialLock: 'Differential lock', wipers: 'Wipers',
        limit: 'Speed limit', left: 'Left indicator', right: 'Right indicator', gameTime: 'Game time', on: 'On', off: 'Off',
        raw: 'Open raw JSON', updated: 'Last update', steering: 'Steering', throttle: 'Throttle', brake: 'Brake',
        connection: 'Connection', driveTitle: 'SCS Telemetry Hub · Driving dashboard',
        fullScreen: 'Full screen', expandView: 'Expand view', compactView: 'Compact view',
        stale: 'Connection lost · Last received values', diagnostics: 'Diagnostics', controls: 'Controls',
        recommended: 'Default', share: 'Open on another device', shareHint: 'Scan the QR code on a device on the same local network.',
        shareUnavailable: 'No network address available. Enable local network access in setup and start the server again.',
        shareError: 'The network address could not be loaded.', address: 'Network address', qr: 'QR code for the dashboard picker',
        arrival: 'Estimated arrival (game time)', deadline: 'Delivery deadline (game time)', timeToDeliver: 'Time to deliver',
        monitorTitle: 'SCS Telemetry Hub · Telemetry monitor', hours: 'h', minutes: 'min',
        sessionHint: 'Start ETS2 or ATS, or use demo mode in the tray app.'
    },
    nl: {
        dashboards: 'Dashboards', choose: 'Kies een dashboard', chooserTitle: 'SCS Telemetry Hub · Dashboards',
        chooseHelp: 'Open op elk scherm een ander dashboard. Ze tonen allemaal dezelfde telemetriesessie.',
        driving: 'Rijdashboard', drivingText: 'Snelheid, versnelling en voertuigstatus naast je route en brandstof.',
        monitor: 'Telemetriemonitor', monitorText: 'Een compacte weergave van losse waarden om de verbinding te testen of een dashboard te ontwikkelen.',
        openDriving: 'Rijdashboard openen', openMonitor: 'Telemetriemonitor openen',
        phone: 'Compacte rijweergave', phoneTitle: 'SCS Telemetry Hub · Compacte rijweergave',
        phoneText: 'Grote cijfers voor snelheid en versnelling, met brandstof en snelheidslimiet. Voor je telefoon.',
        openPhone: 'Compacte weergave openen',
        trip: 'Rit- en opdrachtoverzicht', tripTitle: 'SCS Telemetry Hub · Rit- en opdrachtoverzicht',
        tripText: 'Routeafstand, resterende rijtijd en opdrachtgegevens naast elkaar op een tablet.',
        openTrip: 'Ritoverzicht openen',
        tripStatus: 'Ritstatus', currentJob: 'Huidige opdracht', noJob: 'Geen actieve opdracht', origin: 'Vertrek',
        destination: 'Bestemming', cargo: 'Lading', cargoMass: 'Ladinggewicht', cargoDamage: 'Ladingschade',
        reward: 'Verwachte opbrengst', overdue: 'Te laat',
        plannedDistance: 'Geplande afstand', rest: 'Volgende rustpauze',
        freight: 'Vracht', car: 'Autobezorging', coach: 'Busrit', stage: 'Etappe', demoCargo: 'Staalrollen',
        checking: 'Verbinding maken…', offline: 'Server onbereikbaar', waiting: 'Wachten op het spel',
        noVehicle: 'Laad een voertuig in het spel', paused: 'Gepauzeerd', demo: 'Demomodus', live: 'Live',
        route: 'Route', noRoute: 'Geen routegegevens', activeRoute: 'Actieve route', jobDestination: 'Opdrachtbestemming',
        distance: 'Afstand te gaan', travelTime: 'Rijtijd te gaan',
        speed: 'Snelheid', engine: 'Toerental', gear: 'Versnelling', fuel: 'Brandstof', range: 'Actieradius',
        vehicle: 'Voertuig', lights: 'Dimlicht', highBeam: 'Grootlicht', parking: 'Parkeerrem', cruise: 'Cruise',
        hazard: 'Alarmlichten', airWarning: 'Lage remluchtdruk', unknown: 'Onbeschikbaar',
        engineBrake: 'Motorrem', retarder: 'Retarder',
        beacon: 'Zwaailichten', differentialLock: 'Differentieelslot', wipers: 'Ruitenwissers',
        limit: 'Snelheidslimiet', left: 'Richtingaanwijzer links', right: 'Richtingaanwijzer rechts', gameTime: 'Speltijd', on: 'Aan', off: 'Uit',
        raw: 'Ruwe JSON openen', updated: 'Laatste update', steering: 'Stuurstand', throttle: 'Gas', brake: 'Rem',
        connection: 'Verbinding', driveTitle: 'SCS Telemetry Hub · Rijdashboard',
        fullScreen: 'Schermvullend', expandView: 'Weergave vergroten', compactView: 'Compacte weergave',
        stale: 'Verbinding verbroken · Laatst ontvangen waarden', diagnostics: 'Diagnose', controls: 'Bediening',
        recommended: 'Standaard', share: 'Open op een ander apparaat', shareHint: 'Scan de QR-code met een apparaat op hetzelfde lokale netwerk.',
        shareUnavailable: 'Geen netwerkadres beschikbaar. Schakel lokale netwerktoegang in via de setup en start de server opnieuw.',
        shareError: 'Het netwerkadres kon niet worden opgehaald.', address: 'Netwerkadres', qr: 'QR-code voor de dashboardkiezer',
        arrival: 'Verwachte aankomst (speltijd)', deadline: 'Afleverdeadline (speltijd)', timeToDeliver: 'Tijd tot deadline',
        monitorTitle: 'SCS Telemetry Hub · Telemetriemonitor', hours: 'u', minutes: 'min',
        sessionHint: 'Start ETS2 of ATS, of gebruik de demomodus in de tray-app.'
    }
};

export async function setupLanguage() {
    let language = 'en';
    try {
        const response = await fetch('/api/v1/ui-language', { signal: AbortSignal.timeout(2000) });
        if (response.ok && (await response.json()).language === 'nl') language = 'nl';
    } catch {
        // The dashboard still renders if the server is temporarily unreachable.
    }
    const labels = translations[language];
    document.documentElement.lang = language;
    document.title = labels[document.body.dataset.title];
    for (const element of document.querySelectorAll('[data-text]')) {
        element.textContent = labels[element.dataset.text];
    }
    for (const element of document.querySelectorAll('[data-label]')) {
        element.setAttribute('aria-label', labels[element.dataset.label]);
    }
    return { labels, language };
}

export function write(element, value) {
    const text = String(value);
    if (element.textContent !== text) element.textContent = text;
}

export function renderConnection(element, snapshot, transport, labels) {
    let state = transport === 'connecting' ? 'checking' : 'offline';
    const stale = transport === 'offline' && snapshot?.connected && snapshot.vehicle &&
        document.body.dataset.title !== 'chooserTitle';
    if (snapshot && transport !== 'offline') {
        if (!snapshot.connected) state = 'waiting';
        else if (snapshot.simulated) state = 'demo';
        else if (snapshot.paused) state = 'paused';
        else if (!snapshot.vehicle) state = 'noVehicle';
        else state = 'live';
    }
    element.dataset.state = state;
    document.body.dataset.stale = String(Boolean(stale));
    write(element.querySelector('span'), labels[stale ? 'stale' : state]);
}

export function subscribe(render) {
    const url = new URL('/api/v1/stream', location.href);
    url.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
    let lastFrame = 0;
    let lastSnapshot = null;
    let pollingInProgress = false;
    let stopped = false;
    let socket;
    let retry;

    function receive(snapshot, transport) {
        lastSnapshot = snapshot;
        render(snapshot, transport);
    }

    async function poll() {
        if (stopped || pollingInProgress || Date.now() - lastFrame < 2000) return;
        pollingInProgress = true;
        try {
            const response = await fetch('/api/v1/telemetry', { signal: AbortSignal.timeout(1500), cache: 'no-store' });
            if (!response.ok) throw new Error('Telemetry unavailable');
            const snapshot = await response.json();
            if (!stopped && Date.now() - lastFrame >= 2000) receive(snapshot, 'rest');
        } catch {
            if (!stopped && Date.now() - lastFrame >= 2000) render(lastSnapshot, 'offline');
        } finally {
            pollingInProgress = false;
        }
    }

    function connect() {
        if (stopped) return;
        socket = new WebSocket(url);
        socket.addEventListener('message', event => {
            let snapshot;
            try { snapshot = JSON.parse(event.data); } catch { return; }
            lastFrame = Date.now();
            receive(snapshot, 'websocket');
        });
        socket.addEventListener('close', () => {
            if (!stopped) retry = setTimeout(connect, 1500);
        });
    }

    connect();
    poll();
    const polling = setInterval(poll, 1800);
    window.addEventListener('pagehide', event => {
        if (event.persisted) return;
        stopped = true;
        clearTimeout(retry);
        clearInterval(polling);
        socket?.close();
    });
}
