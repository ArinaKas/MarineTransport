const loginScreen = document.getElementById('loginScreen');
const appScreen = document.getElementById('appScreen');
const loginForm = document.getElementById('loginForm');
const loginError = document.getElementById('loginError');
const navigation = document.getElementById('navigation');
const pageTitle = document.getElementById('pageTitle');
const pageContent = document.getElementById('pageContent');
const userInfo = document.getElementById('userInfo');

let currentUser = null;

const dispatcherPages = [
    { id: 'home', title: 'Главная', icon: '⌂' },
    { id: 'ships', title: 'Суда', icon: '▣' },
    { id: 'crew', title: 'Члены экипажей', icon: '♙' },
    { id: 'teams', title: 'Команды судов', icon: '♧' },
    { id: 'ports', title: 'Порты', icon: '♧' },
    { id: 'routes', title: 'Маршруты', icon: '↗' },
    { id: 'trips', title: 'Рейсы', icon: '⚓' },
    { id: 'cargo', title: 'Грузовые операции', icon: '▤' },
    { id: 'passengers', title: 'Пассажирские операции', icon: '♧' },
    { id: 'incidents', title: 'Происшествия', icon: '!' },
    { id: 'reports', title: 'Отчёты', icon: '▥' },
];

const captainPages = [
    { id: 'home', title: 'Главная', icon: '⌂' },
    { id: 'trips', title: 'Мои рейсы', icon: '⚓' },
    { id: 'incidents', title: 'Происшествия', icon: '!' },
];

async function apiRequest(url, options = {}) {
    const response = await fetch(url, {
        credentials: 'same-origin',
        ...options,
        headers: {
            'Content-Type': 'application/json',
            ...(options.headers || {}),
        },
    });

    const text = await response.text();
    let data = null;

    try {
        data = text ? JSON.parse(text) : null;
    } catch {
        data = text;
    }

    if (!response.ok) {
        throw new Error(
            data?.message ||
                data?.title ||
                `Ошибка запроса: ${response.status}`,
        );
    }

    return data;
}

function getRole(user) {
    const role = user?.role ?? user?.userRole ?? user?.Role ?? user?.UserRole;

    if (Array.isArray(role)) {
        return role[0];
    }

    return role;
}

function getUserName(user) {
    return (
        user?.username ??
        user?.userName ??
        user?.login ??
        user?.name ??
        user?.Login ??
        'Пользователь'
    );
}

async function loadCurrentUser() {
    currentUser = await apiRequest('/api/auth/me');
    showApplication();
}

function showApplication() {
    loginScreen.classList.add('hidden');
    appScreen.classList.remove('hidden');

    const role = getRole(currentUser);
    const isDispatcher = role === 'Dispatcher' || role === 0;
    const isCaptain = role === 'Captain' || role === 1;

    if (!isDispatcher && !isCaptain) {
        throw new Error('Не удалось определить роль пользователя.');
    }

    const pages = isDispatcher ? dispatcherPages : captainPages;

    userInfo.innerHTML = `
        <strong>${escapeHtml(getUserName(currentUser))}</strong>
        <span>${isDispatcher ? 'Диспетчер' : 'Капитан'}</span>
    `;

    navigation.innerHTML = '';

    pages.forEach((page) => {
        const button = document.createElement('button');
        button.className = 'nav-item';
        button.dataset.page = page.id;
        button.textContent = `${page.icon}  ${page.title}`;

        button.addEventListener('click', () => openPage(page));

        navigation.appendChild(button);
    });

    openPage(pages[0]);
}

function escapeHtml(value) {
    return String(value).replace(
        /[&<>"']/g,
        (char) =>
            ({
                '&': '&amp;',
                '<': '&lt;',
                '>': '&gt;',
                '"': '&quot;',
                "'": '&#039;',
            })[char],
    );
}

function openPage(page) {
    pageTitle.textContent = page.title;

    document.querySelectorAll('.nav-item').forEach((button) => {
        button.classList.toggle('active', button.dataset.page === page.id);
    });

    if (page.id === 'home') {
        pageContent.innerHTML = `
            <div class="welcome-panel">
                <p class="eyebrow">ПАНЕЛЬ УПРАВЛЕНИЯ</p>
                <h1>Добро пожаловать, ${escapeHtml(getUserName(currentUser))}!</h1>
                <p>Рабочее пространство информационной системы
                   «Морские перевозки».</p>
            </div>
        `;
        return;
    }

    if (page.id === 'ships') {
        loadShips();
        return;
    }

    if (page.id === 'crew') {
        loadCrewMembers();
        return;
    }

    if (page.id === 'teams') {
        loadShipTeams();
        return;
    }

    if (page.id === 'ports') {
        loadPorts();
        return;
    }

    if (page.id === 'routes') {
        loadRoutes();
        return;
    }

    if (page.id === 'trips') {
        loadTrips();
        return;
    }

    if (page.id === 'cargo-operations') {
        loadCargoOperations();
        return;
    }

    pageContent.innerHTML = `
        <div class="welcome-panel">
            <p class="eyebrow">РАБОЧИЙ РАЗДЕЛ</p>
            <h1>${escapeHtml(page.title)}</h1>
            <p>Раздел подготовлен. Подключение данных и операций
               будет выполнено следующим этапом.</p>
        </div>
    `;
}

const shipTypes = {
    0: 'Грузовое',
    1: 'Пассажирское',
    2: 'Паром',
};

const shipStatuses = {
    0: 'Доступно',
    1: 'Назначено',
    2: 'В рейсе',
    3: 'На обслуживании',
    4: 'Неактивно',
};

async function loadShips() {
    pageContent.innerHTML = `
        <div class="section-header">
            <div>
                <p class="eyebrow">УПРАВЛЕНИЕ ФЛОТОМ</p>
                <h1>Суда</h1>
                <p>Список судов информационной системы.</p>
            </div>
            <button class="primary-button" id="addShipButton">
                + Добавить судно
            </button>
        </div>
        <div id="shipsContainer" class="data-container">
            Загрузка данных...
        </div>
    `;

    document
        .getElementById('addShipButton')
        .addEventListener('click', () => showShipForm());

    try {
        const ships = await apiRequest('/api/ships');
        renderShips(ships);
    } catch (error) {
        document.getElementById('shipsContainer').innerHTML = `
            <div class="error-message">
                Не удалось загрузить суда: ${escapeHtml(error.message)}
            </div>
        `;
    }
}

function renderShips(ships) {
    const container = document.getElementById('shipsContainer');

    if (!container) return;

    if (!ships || ships.length === 0) {
        container.innerHTML = `
            <div class="empty-state">
                <h3>Судов пока нет</h3>
                <p>Добавьте первое судно в систему.</p>
            </div>
        `;
        return;
    }

    container.innerHTML = `
        <div class="table-wrapper">
            <table class="data-table">
                <thead>
                    <tr>
                        <th>Регистрационный номер</th>
                        <th>Название</th>
                        <th>Тип</th>
                        <th>Грузовая вместимость</th>
                        <th>Пассажировместимость</th>
                        <th>Статус</th>
                        <th>Действия</th>
                    </tr>
                </thead>
                <tbody>
                    ${ships
                        .map(
                            (ship) => `
                        <tr>
                            <td>${escapeHtml(ship.registrationNumber)}</td>
                            <td>${escapeHtml(ship.name)}</td>
                            <td>${shipTypes[ship.shipType] ?? 'Неизвестно'}</td>
                            <td>${ship.cargoCapacity}</td>
                            <td>${ship.passengerCapacity}</td>
                            <td>
                                <span class="status-label">
                                    ${shipStatuses[ship.shipStatus] ?? 'Неизвестно'}
                                </span>
                            </td>
                            <td class="table-actions">
                                <button class="secondary-button edit-ship"
                                    data-id="${ship.id}">
                                    Изменить
                                </button>
                                <button class="danger-button delete-ship"
                                    data-id="${ship.id}">
                                    Удалить
                                </button>
                            </td>
                        </tr>
                    `,
                        )
                        .join('')}
                </tbody>
            </table>
        </div>
    `;

    container.querySelectorAll('.edit-ship').forEach((button) => {
        button.addEventListener('click', () => {
            editShip(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.delete-ship').forEach((button) => {
        button.addEventListener('click', () => {
            deleteShip(Number(button.dataset.id));
        });
    });
}

function showShipForm(ship = null) {
    const isEditing = ship !== null;

    pageContent.innerHTML = `
        <div class="form-panel">
            <p class="eyebrow">УПРАВЛЕНИЕ ФЛОТОМ</p>
            <h1>${isEditing ? 'Редактирование судна' : 'Добавление судна'}</h1>

            <form id="shipForm" class="data-form">
                <label>
                    Регистрационный номер
                    <input type="text" id="shipRegistrationNumber"
                        value="${escapeHtml(ship?.registrationNumber ?? '')}"
                        required maxlength="50">
                </label>

                <label>
                    Название судна
                    <input type="text" id="shipName"
                        value="${escapeHtml(ship?.name ?? '')}"
                        required maxlength="100">
                </label>

                <label>
                    Тип судна
                    <select id="shipType" required>
                        <option value="0" ${ship?.shipType === 0 ? 'selected' : ''}>
                            Грузовое
                        </option>
                        <option value="1" ${ship?.shipType === 1 ? 'selected' : ''}>
                            Пассажирское
                        </option>
                        <option value="2" ${ship?.shipType === 2 ? 'selected' : ''}>
                            Паром
                        </option>
                    </select>
                </label>

                <label>
                    Грузовая вместимость
                    <input type="number" id="shipCargoCapacity"
                        value="${ship?.cargoCapacity ?? 0}"
                        min="0" step="0.01" required>
                </label>

                <label>
                    Пассажировместимость
                    <input type="number" id="shipPassengerCapacity"
                        value="${ship?.passengerCapacity ?? 0}"
                        min="0" step="1" required>
                </label>

                <label>
                    Статус
                    <select id="shipStatus" required>
                        ${Object.entries(shipStatuses)
                            .map(
                                ([value, name]) => `
                            <option value="${value}"
                                ${Number(ship?.shipStatus ?? 0) === Number(value) ? 'selected' : ''}>
                                ${name}
                            </option>
                        `,
                            )
                            .join('')}
                    </select>
                </label>

                <div id="shipFormError" class="error-message"></div>

                <div class="form-actions">
                    <button type="submit" class="primary-button">
                        ${isEditing ? 'Сохранить изменения' : 'Добавить судно'}
                    </button>
                    <button type="button" class="secondary-button"
                        id="cancelShipForm">
                        Отмена
                    </button>
                </div>
            </form>
        </div>
    `;

    document
        .getElementById('cancelShipForm')
        .addEventListener('click', loadShips);

    document
        .getElementById('shipForm')
        .addEventListener('submit', async (event) => {
            event.preventDefault();

            const errorElement = document.getElementById('shipFormError');
            errorElement.textContent = '';

            const shipData = {
                registrationNumber: document
                    .getElementById('shipRegistrationNumber')
                    .value.trim(),
                name: document.getElementById('shipName').value.trim(),
                shipType: Number(document.getElementById('shipType').value),
                cargoCapacity: Number(
                    document.getElementById('shipCargoCapacity').value,
                ),
                passengerCapacity: Number(
                    document.getElementById('shipPassengerCapacity').value,
                ),
                shipStatus: Number(document.getElementById('shipStatus').value),
            };

            try {
                await apiRequest(
                    isEditing ? `/api/ships/${ship.id}` : '/api/ships',
                    {
                        method: isEditing ? 'PUT' : 'POST',
                        body: JSON.stringify(shipData),
                    },
                );

                await loadShips();
            } catch (error) {
                errorElement.textContent = error.message;
            }
        });
}

async function editShip(id) {
    try {
        const ship = await apiRequest(`/api/ships/${id}`);
        showShipForm(ship);
    } catch (error) {
        alert(`Не удалось загрузить данные судна: ${error.message}`);
    }
}

async function deleteShip(id) {
    if (!confirm('Вы действительно хотите удалить это судно?')) {
        return;
    }

    try {
        await apiRequest(`/api/ships/${id}`, {
            method: 'DELETE',
        });

        await loadShips();
    } catch (error) {
        alert(`Не удалось удалить судно: ${error.message}`);
    }
}

const crewStatuses = {
    Available: 'Свободен',
    Assigned: 'Назначен',
    Unavailable: 'Недоступен',
};

function getCrewStatusName(status) {
    return crewStatuses[status] ?? 'Неизвестно';
}

function loadCrewMembers() {
    pageContent.innerHTML = `
        <div class="section-header">
            <div>
                <p class="eyebrow">УПРАВЛЕНИЕ ПЕРСОНАЛОМ</p>
                <h1>Члены экипажей</h1>
                <p>Справочник членов экипажей судов.</p>
            </div>
            <button class="primary-button" id="addCrewButton">
                + Добавить сотрудника
            </button>
        </div>

        <div id="crewContainer" class="data-container">
            Загрузка данных...
        </div>
    `;

    document
        .getElementById('addCrewButton')
        .addEventListener('click', () => showCrewForm());

    apiRequest('/api/crew-members')
        .then(renderCrewMembers)
        .catch((error) => {
            const container = document.getElementById('crewContainer');

            if (container) {
                container.innerHTML = `
                    <div class="error-message">
                        Не удалось загрузить экипаж:
                        ${escapeHtml(error.message)}
                    </div>
                `;
            }
        });
}

function renderCrewMembers(members) {
    const container = document.getElementById('crewContainer');

    if (!container) return;

    if (!members || members.length === 0) {
        container.innerHTML = `
            <div class="empty-state">
                <h3>Список экипажа пуст</h3>
                <p>Добавьте первого сотрудника.</p>
            </div>
        `;
        return;
    }

    container.innerHTML = `
        <div class="table-wrapper">
            <table class="data-table">
                <thead>
                    <tr>
                        <th>Фамилия</th>
                        <th>Имя</th>
                        <th>Должность</th>
                        <th>Номер документа</th>
                        <th>Статус</th>
                        <th>Действия</th>
                    </tr>
                </thead>
                <tbody>
                    ${members
                        .map(
                            (member) => `
                        <tr>
                            <td>${escapeHtml(member.lastName)}</td>
                            <td>${escapeHtml(member.firstName)}</td>
                            <td>${escapeHtml(member.position)}</td>
                            <td>${escapeHtml(member.documentNumber)}</td>
                            <td>
                                <span class="status-label">
                                    ${getCrewStatusName(member.status)}
                                </span>
                            </td>
                            <td class="table-actions">
                                <button class="secondary-button edit-crew"
                                    data-id="${member.id}">
                                    Изменить
                                </button>
                                <button class="danger-button delete-crew"
                                    data-id="${member.id}">
                                    Удалить
                                </button>
                            </td>
                        </tr>
                    `,
                        )
                        .join('')}
                </tbody>
            </table>
        </div>
    `;

    container.querySelectorAll('.edit-crew').forEach((button) => {
        button.addEventListener('click', () => {
            editCrewMember(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.delete-crew').forEach((button) => {
        button.addEventListener('click', () => {
            deleteCrewMember(Number(button.dataset.id));
        });
    });
}

function showCrewForm(member = null) {
    const isEditing = member !== null;

    pageContent.innerHTML = `
        <div class="form-panel">
            <p class="eyebrow">УПРАВЛЕНИЕ ПЕРСОНАЛОМ</p>
            <h1>${isEditing ? 'Редактирование сотрудника' : 'Добавление сотрудника'}</h1>

            <form id="crewForm" class="data-form">
                <label>
                    Фамилия
                    <input type="text" id="crewLastName"
                        value="${escapeHtml(member?.lastName ?? '')}"
                        required maxlength="100">
                </label>

                <label>
                    Имя
                    <input type="text" id="crewFirstName"
                        value="${escapeHtml(member?.firstName ?? '')}"
                        required maxlength="100">
                </label>

                <label>
                    Должность
                    <input type="text" id="crewPosition"
                        value="${escapeHtml(member?.position ?? '')}"
                        required maxlength="100">
                </label>

                <label>
                    Номер документа
                    <input type="text" id="crewDocumentNumber"
                        value="${escapeHtml(member?.documentNumber ?? '')}"
                        required maxlength="100">
                </label>

                <label>
                    Статус
                    <select id="crewStatus" required>
                        ${
                            member?.status === 'Assigned'
                                ? `
                            <option value="1" selected>Назначен</option>
                        `
                                : ''
                        }
                        <option value="0"
                            ${!member || member.status === 'Available' ? 'selected' : ''}>
                            Свободен
                        </option>
                        <option value="2"
                            ${member?.status === 'Unavailable' ? 'selected' : ''}>
                            Недоступен
                        </option>
                    </select>
                </label>

                <div id="crewFormError" class="error-message"></div>

                <div class="form-actions">
                    <button type="submit" class="primary-button">
                        ${isEditing ? 'Сохранить изменения' : 'Добавить сотрудника'}
                    </button>
                    <button type="button" class="secondary-button"
                        id="cancelCrewForm">
                        Отмена
                    </button>
                </div>
            </form>
        </div>
    `;

    document
        .getElementById('cancelCrewForm')
        .addEventListener('click', loadCrewMembers);

    document
        .getElementById('crewForm')
        .addEventListener('submit', async (event) => {
            event.preventDefault();

            const errorElement = document.getElementById('crewFormError');
            errorElement.textContent = '';

            const crewData = {
                lastName: document.getElementById('crewLastName').value.trim(),
                firstName: document
                    .getElementById('crewFirstName')
                    .value.trim(),
                position: document.getElementById('crewPosition').value.trim(),
                documentNumber: document
                    .getElementById('crewDocumentNumber')
                    .value.trim(),
                status: Number(document.getElementById('crewStatus').value),
            };

            try {
                await apiRequest(
                    isEditing
                        ? `/api/crew-members/${member.id}`
                        : '/api/crew-members',
                    {
                        method: isEditing ? 'PUT' : 'POST',
                        body: JSON.stringify(crewData),
                    },
                );

                await loadCrewMembers();
            } catch (error) {
                errorElement.textContent = error.message;
            }
        });
}

async function editCrewMember(id) {
    try {
        const member = await apiRequest(`/api/crew-members/${id}`);
        showCrewForm(member);
    } catch (error) {
        alert(`Не удалось загрузить сотрудника: ${error.message}`);
    }
}

async function deleteCrewMember(id) {
    if (!confirm('Вы действительно хотите удалить этого сотрудника?')) {
        return;
    }

    try {
        await apiRequest(`/api/crew-members/${id}`, {
            method: 'DELETE',
        });

        await loadCrewMembers();
    } catch (error) {
        alert(`Не удалось удалить сотрудника: ${error.message}`);
    }
}

function isAvailableStatus(status) {
    return status === 0 || status === 'Available';
}

function formatDate(value) {
    if (!value) return '—';

    return new Date(value).toLocaleString('ru-RU', {
        dateStyle: 'short',
        timeStyle: 'short',
    });
}

async function loadShipTeams() {
    pageContent.innerHTML = `
        <div class="section-header">
            <div>
                <p class="eyebrow">УПРАВЛЕНИЕ ПЕРСОНАЛОМ</p>
                <h1>Команды судов</h1>
                <p>Формирование и управление судовыми командами.</p>
            </div>
            <button class="primary-button" id="addTeamButton">
                + Создать команду
            </button>
        </div>

        <div id="teamsContainer" class="data-container">
            Загрузка данных...
        </div>
    `;

    document
        .getElementById('addTeamButton')
        .addEventListener('click', showCreateTeamForm);

    try {
        const teams = await apiRequest('/api/ship-teams');
        renderShipTeams(teams);
    } catch (error) {
        const container = document.getElementById('teamsContainer');

        if (container) {
            container.innerHTML = `
                <div class="error-message">
                    Не удалось загрузить команды:
                    ${escapeHtml(error.message)}
                </div>
            `;
        }
    }
}

function renderShipTeams(teams) {
    const container = document.getElementById('teamsContainer');

    if (!container) return;

    if (!teams || teams.length === 0) {
        container.innerHTML = `
            <div class="empty-state">
                <h3>Команд пока нет</h3>
                <p>Создайте первую команду для одного из судов.</p>
            </div>
        `;
        return;
    }

    container.innerHTML = `
        <div class="teams-list">
            ${teams
                .map((team) => {
                    const isActive = !team.endDate;

                    return `
                    <div class="team-card">
                        <div class="team-card-header">
                            <div>
                                <p class="eyebrow">
                                    ${isActive ? 'ДЕЙСТВУЮЩАЯ КОМАНДА' : 'ЗАВЕРШЁННАЯ КОМАНДА'}
                                </p>
                                <h2>${escapeHtml(team.shipName)}</h2>
                            </div>

                            <span class="status-label">
                                ${isActive ? 'Действует' : 'Завершена'}
                            </span>
                        </div>

                        <div class="team-dates">
                            <span>Назначена: ${formatDate(team.assignmentDate)}</span>
                            <span>Завершена: ${formatDate(team.endDate)}</span>
                        </div>

                        <h3>Состав команды</h3>

                        ${
                            team.crewMembers?.length
                                ? `
                                <div class="team-members">
                                    ${team.crewMembers
                                        .map(
                                            (member) => `
                                        <div class="team-member">
                                            <div>
                                                <strong>
                                                    ${escapeHtml(member.lastName)}
                                                    ${escapeHtml(member.firstName)}
                                                </strong>
                                                <p>
                                                    ${escapeHtml(member.position)}
                                                </p>
                                            </div>

                                            ${
                                                isActive
                                                    ? `
                                                <button class="danger-button remove-team-member"
                                                    data-team-id="${team.id}"
                                                    data-member-id="${member.id}">
                                                    Исключить
                                                </button>
                                            `
                                                    : ''
                                            }
                                        </div>
                                    `,
                                        )
                                        .join('')}
                                </div>
                            `
                                : '<p>Состав команды не указан.</p>'
                        }

                        ${
                            isActive
                                ? `
                            <div class="team-actions">
                                <button class="secondary-button add-team-member"
                                    data-team-id="${team.id}">
                                    + Добавить сотрудника
                                </button>

                                <button class="danger-button close-team"
                                    data-team-id="${team.id}">
                                    Завершить команду
                                </button>
                            </div>
                        `
                                : ''
                        }
                    </div>
                `;
                })
                .join('')}
        </div>
    `;

    container.querySelectorAll('.add-team-member').forEach((button) => {
        button.addEventListener('click', () => {
            showAddTeamMemberForm(Number(button.dataset.teamId));
        });
    });

    container.querySelectorAll('.remove-team-member').forEach((button) => {
        button.addEventListener('click', () => {
            removeTeamMember(
                Number(button.dataset.teamId),
                Number(button.dataset.memberId),
            );
        });
    });

    container.querySelectorAll('.close-team').forEach((button) => {
        button.addEventListener('click', () => {
            closeShipTeam(Number(button.dataset.teamId));
        });
    });
}

async function showCreateTeamForm() {
    try {
        const [ships, members] = await Promise.all([
            apiRequest('/api/ships'),
            apiRequest('/api/crew-members'),
        ]);

        const availableShips = ships.filter((ship) =>
            isAvailableStatus(ship.shipStatus),
        );

        const availableMembers = members.filter((member) =>
            isAvailableStatus(member.status),
        );

        pageContent.innerHTML = `
            <div class="form-panel">
                <p class="eyebrow">УПРАВЛЕНИЕ ПЕРСОНАЛОМ</p>
                <h1>Создание команды</h1>

                <form id="createTeamForm" class="data-form">
                    <label class="full-width-field">
                        Судно
                        <select id="teamShipId" required>
                            <option value="">Выберите судно</option>
                            ${availableShips
                                .map(
                                    (ship) => `
                                <option value="${ship.id}">
                                    ${escapeHtml(ship.name)}
                                    (${escapeHtml(ship.registrationNumber)})
                                </option>
                            `,
                                )
                                .join('')}
                        </select>
                    </label>

                    <div class="full-width-field">
                        <h3>Состав команды</h3>
                        <p>Выберите одного или нескольких свободных сотрудников.</p>

                        <div class="crew-selection">
                            ${
                                availableMembers.length
                                    ? availableMembers
                                          .map(
                                              (member) => `
                                    <label class="crew-selection-item">
                                        <input type="checkbox"
                                            name="crewMemberIds"
                                            value="${member.id}">
                                        <span>
                                            <strong>
                                                ${escapeHtml(member.lastName)}
                                                ${escapeHtml(member.firstName)}
                                            </strong>
                                            <small>${escapeHtml(member.position)}</small>
                                        </span>
                                    </label>
                                `,
                                          )
                                          .join('')
                                    : '<p>Нет свободных сотрудников.</p>'
                            }
                        </div>
                    </div>

                    <div id="createTeamError"
                        class="error-message full-width-field"></div>

                    <div class="form-actions">
                        <button type="submit" class="primary-button"
                            ${
                                availableShips.length === 0 ||
                                availableMembers.length === 0
                                    ? 'disabled'
                                    : ''
                            }>
                            Создать команду
                        </button>

                        <button type="button" class="secondary-button"
                            id="cancelCreateTeam">
                            Отмена
                        </button>
                    </div>
                </form>

                ${
                    availableShips.length === 0
                        ? '<p class="error-message">Нет свободных судов для создания команды.</p>'
                        : ''
                }
            </div>
        `;

        document
            .getElementById('cancelCreateTeam')
            .addEventListener('click', loadShipTeams);

        document
            .getElementById('createTeamForm')
            .addEventListener('submit', async (event) => {
                event.preventDefault();

                const errorElement = document.getElementById('createTeamError');

                const shipId = Number(
                    document.getElementById('teamShipId').value,
                );

                const crewMemberIds = Array.from(
                    document.querySelectorAll(
                        'input[name="crewMemberIds"]:checked',
                    ),
                ).map((input) => Number(input.value));

                if (!shipId) {
                    errorElement.textContent = 'Выберите судно.';
                    return;
                }

                if (crewMemberIds.length === 0) {
                    errorElement.textContent =
                        'Выберите хотя бы одного сотрудника.';
                    return;
                }

                try {
                    await apiRequest('/api/ship-teams', {
                        method: 'POST',
                        body: JSON.stringify({
                            shipId,
                            crewMemberIds,
                        }),
                    });

                    await loadShipTeams();
                } catch (error) {
                    errorElement.textContent = error.message;
                }
            });
    } catch (error) {
        pageContent.innerHTML = `
            <div class="error-message">
                Не удалось подготовить форму:
                ${escapeHtml(error.message)}
            </div>
            <button class="secondary-button" id="backToTeams">
                Назад
            </button>
        `;

        document
            .getElementById('backToTeams')
            .addEventListener('click', loadShipTeams);
    }
}

async function showAddTeamMemberForm(teamId) {
    try {
        const members = await apiRequest('/api/crew-members');

        const availableMembers = members.filter((member) =>
            isAvailableStatus(member.status),
        );

        if (availableMembers.length === 0) {
            alert('Нет свободных сотрудников для добавления.');
            return;
        }

        pageContent.innerHTML = `
            <div class="form-panel">
                <p class="eyebrow">СОСТАВ КОМАНДЫ</p>
                <h1>Добавление сотрудника</h1>

                <form id="addTeamMemberForm" class="data-form">
                    <label class="full-width-field">
                        Сотрудник
                        <select id="newTeamMemberId" required>
                            <option value="">Выберите сотрудника</option>
                            ${availableMembers
                                .map(
                                    (member) => `
                                <option value="${member.id}">
                                    ${escapeHtml(member.lastName)}
                                    ${escapeHtml(member.firstName)}
                                    — ${escapeHtml(member.position)}
                                </option>
                            `,
                                )
                                .join('')}
                        </select>
                    </label>

                    <div id="addTeamMemberError"
                        class="error-message full-width-field"></div>

                    <div class="form-actions">
                        <button type="submit" class="primary-button">
                            Добавить
                        </button>
                        <button type="button" class="secondary-button"
                            id="cancelAddTeamMember">
                            Отмена
                        </button>
                    </div>
                </form>
            </div>
        `;

        document
            .getElementById('cancelAddTeamMember')
            .addEventListener('click', loadShipTeams);

        document
            .getElementById('addTeamMemberForm')
            .addEventListener('submit', async (event) => {
                event.preventDefault();

                const memberId = Number(
                    document.getElementById('newTeamMemberId').value,
                );

                const errorElement =
                    document.getElementById('addTeamMemberError');

                if (!memberId) {
                    errorElement.textContent = 'Выберите сотрудника.';
                    return;
                }

                try {
                    await apiRequest(
                        `/api/ship-teams/${teamId}/members/${memberId}`,
                        { method: 'POST' },
                    );

                    await loadShipTeams();
                } catch (error) {
                    errorElement.textContent = error.message;
                }
            });
    } catch (error) {
        alert(`Не удалось загрузить сотрудников: ${error.message}`);
    }
}

async function removeTeamMember(teamId, memberId) {
    if (!confirm('Исключить сотрудника из команды?')) {
        return;
    }

    try {
        await apiRequest(`/api/ship-teams/${teamId}/members/${memberId}`, {
            method: 'DELETE',
        });

        await loadShipTeams();
    } catch (error) {
        alert(`Не удалось исключить сотрудника: ${error.message}`);
    }
}

async function closeShipTeam(teamId) {
    if (
        !confirm(
            'Завершить работу команды? Все её участники снова станут свободными.',
        )
    ) {
        return;
    }

    try {
        await apiRequest(`/api/ship-teams/${teamId}/close`, {
            method: 'POST',
        });

        await loadShipTeams();
    } catch (error) {
        alert(`Не удалось завершить команду: ${error.message}`);
    }
}

async function loadPorts() {
    pageContent.innerHTML = `
        <div class="section-header">
            <div>
                <p class="eyebrow">СПРАВОЧНИК ИНФРАСТРУКТУРЫ</p>
                <h1>Порты</h1>
                <p>Управление морскими портами системы.</p>
            </div>

            <button class="primary-button" id="addPortButton">
                + Добавить порт
            </button>
        </div>

        <div id="portsContainer" class="data-container">
            Загрузка данных...
        </div>
    `;

    document
        .getElementById('addPortButton')
        .addEventListener('click', () => showPortForm());

    try {
        const ports = await apiRequest('/api/ports');
        renderPorts(ports);
    } catch (error) {
        const container = document.getElementById('portsContainer');

        if (container) {
            container.innerHTML = `
                <div class="error-message">
                    Не удалось загрузить порты:
                    ${escapeHtml(error.message)}
                </div>
            `;
        }
    }
}

function renderPorts(ports) {
    const container = document.getElementById('portsContainer');

    if (!container) return;

    if (!ports || ports.length === 0) {
        container.innerHTML = `
            <div class="empty-state">
                <h3>Портов пока нет</h3>
                <p>Добавьте первый порт в справочник.</p>
            </div>
        `;
        return;
    }

    container.innerHTML = `
        <div class="table-wrapper">
            <table class="data-table">
                <thead>
                    <tr>
                        <th>Название порта</th>
                        <th>Страна</th>
                        <th>Адрес</th>
                        <th>Действия</th>
                    </tr>
                </thead>

                <tbody>
                    ${ports
                        .map(
                            (port) => `
                        <tr>
                            <td>${escapeHtml(port.name)}</td>
                            <td>${escapeHtml(port.country)}</td>
                            <td>${escapeHtml(port.address)}</td>
                            <td class="table-actions">
                                <button class="secondary-button edit-port"
                                    data-id="${port.id}">
                                    Изменить
                                </button>

                                <button class="danger-button delete-port"
                                    data-id="${port.id}">
                                    Удалить
                                </button>
                            </td>
                        </tr>
                    `,
                        )
                        .join('')}
                </tbody>
            </table>
        </div>
    `;

    container.querySelectorAll('.edit-port').forEach((button) => {
        button.addEventListener('click', () => {
            editPort(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.delete-port').forEach((button) => {
        button.addEventListener('click', () => {
            deletePort(Number(button.dataset.id));
        });
    });
}

function showPortForm(port = null) {
    const isEditing = port !== null;

    pageContent.innerHTML = `
        <div class="form-panel">
            <p class="eyebrow">СПРАВОЧНИК ИНФРАСТРУКТУРЫ</p>

            <h1>
                ${isEditing ? 'Редактирование порта' : 'Добавление порта'}
            </h1>

            <form id="portForm" class="data-form">
                <label>
                    Название порта
                    <input type="text"
                        id="portName"
                        value="${escapeHtml(port?.name ?? '')}"
                        maxlength="100"
                        required>
                </label>

                <label>
                    Страна
                    <input type="text"
                        id="portCountry"
                        value="${escapeHtml(port?.country ?? '')}"
                        maxlength="100"
                        required>
                </label>

                <label class="full-width-field">
                    Адрес
                    <input type="text"
                        id="portAddress"
                        value="${escapeHtml(port?.address ?? '')}"
                        maxlength="200"
                        required>
                </label>

                <div id="portFormError"
                    class="error-message full-width-field"></div>

                <div class="form-actions">
                    <button type="submit" class="primary-button">
                        ${isEditing ? 'Сохранить изменения' : 'Добавить порт'}
                    </button>

                    <button type="button"
                        class="secondary-button"
                        id="cancelPortForm">
                        Отмена
                    </button>
                </div>
            </form>
        </div>
    `;

    document
        .getElementById('cancelPortForm')
        .addEventListener('click', loadPorts);

    document
        .getElementById('portForm')
        .addEventListener('submit', async (event) => {
            event.preventDefault();

            const errorElement = document.getElementById('portFormError');
            errorElement.textContent = '';

            const portData = {
                name: document.getElementById('portName').value.trim(),
                country: document.getElementById('portCountry').value.trim(),
                address: document.getElementById('portAddress').value.trim(),
            };

            if (!portData.name || !portData.country || !portData.address) {
                errorElement.textContent = 'Заполните все поля формы.';
                return;
            }

            try {
                await apiRequest(
                    isEditing ? `/api/ports/${port.id}` : '/api/ports',
                    {
                        method: isEditing ? 'PUT' : 'POST',
                        body: JSON.stringify(portData),
                    },
                );

                await loadPorts();
            } catch (error) {
                errorElement.textContent = error.message;
            }
        });
}

async function editPort(id) {
    try {
        const port = await apiRequest(`/api/ports/${id}`);
        showPortForm(port);
    } catch (error) {
        alert(`Не удалось загрузить порт: ${error.message}`);
    }
}

async function deletePort(id) {
    if (!confirm('Вы действительно хотите удалить этот порт?')) {
        return;
    }

    try {
        await apiRequest(`/api/ports/${id}`, {
            method: 'DELETE',
        });

        await loadPorts();
    } catch (error) {
        alert(
            `Не удалось удалить порт: ${error.message}\n\n` +
                'Возможно, он используется в маршрутах или рейсах.',
        );
    }
}

async function loadRoutes() {
    pageContent.innerHTML = `
        <div class="section-header">
            <div>
                <p class="eyebrow">ПЛАНИРОВАНИЕ ПЕРЕВОЗОК</p>
                <h1>Маршруты</h1>
                <p>Управление маршрутами и последовательностью портов.</p>
            </div>

            <button class="primary-button" id="addRouteButton">
                + Создать маршрут
            </button>
        </div>

        <div id="routesContainer" class="data-container">
            Загрузка данных...
        </div>
    `;

    document
        .getElementById('addRouteButton')
        .addEventListener('click', () => showRouteForm());

    try {
        const routes = await apiRequest('/api/routes');
        renderRoutes(routes);
    } catch (error) {
        const container = document.getElementById('routesContainer');

        if (container) {
            container.innerHTML = `
                <div class="error-message">
                    Не удалось загрузить маршруты:
                    ${escapeHtml(error.message)}
                </div>
            `;
        }
    }
}

function renderRoutes(routes) {
    const container = document.getElementById('routesContainer');

    if (!container) return;

    if (!routes || routes.length === 0) {
        container.innerHTML = `
            <div class="empty-state">
                <h3>Маршрутов пока нет</h3>
                <p>Создайте первый маршрут и добавьте в него порты.</p>
            </div>
        `;
        return;
    }

    container.innerHTML = `
        <div class="routes-list">
            ${routes
                .map(
                    (route) => `
                <div class="route-card">
                    <div class="route-card-header">
                        <div>
                            <p class="eyebrow">МАРШРУТ № ${route.id}</p>
                            <h2>${escapeHtml(route.name)}</h2>
                            <p class="route-description">
                                ${escapeHtml(route.description || 'Описание отсутствует')}
                            </p>
                        </div>
                    </div>

                    <h3>Последовательность остановок</h3>

                    ${
                        route.stops?.length
                            ? `
                            <div class="route-stops">
                                ${route.stops
                                    .slice()
                                    .sort(
                                        (a, b) =>
                                            a.sequenceNumber - b.sequenceNumber,
                                    )
                                    .map(
                                        (stop, index) => `
                                        <div class="route-stop">
                                            <span class="route-stop-number">
                                                ${stop.sequenceNumber}
                                            </span>

                                            <div class="route-stop-info">
                                                <strong>
                                                    ${escapeHtml(stop.portName)}
                                                </strong>
                                            </div>

                                            <div class="route-stop-actions">
                                                <button class="secondary-button edit-route-stop"
                                                    data-route-id="${route.id}"
                                                    data-stop-id="${stop.id}"
                                                    data-sequence="${stop.sequenceNumber}">
                                                    Порядок
                                                </button>

                                                <button class="danger-button delete-route-stop"
                                                    data-route-id="${route.id}"
                                                    data-stop-id="${stop.id}">
                                                    Удалить
                                                </button>
                                            </div>
                                        </div>
                                    `,
                                    )
                                    .join('')}
                            </div>
                        `
                            : '<p class="empty-stops">Остановки ещё не добавлены.</p>'
                    }

                    <div class="route-actions">
                        <button class="primary-button add-route-stop"
                            data-route-id="${route.id}">
                            + Добавить остановку
                        </button>

                        <button class="secondary-button edit-route"
                            data-id="${route.id}">
                            Изменить маршрут
                        </button>

                        <button class="danger-button delete-route"
                            data-id="${route.id}">
                            Удалить маршрут
                        </button>
                    </div>
                </div>
            `,
                )
                .join('')}
        </div>
    `;

    container.querySelectorAll('.edit-route').forEach((button) => {
        button.addEventListener('click', () => {
            editRoute(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.delete-route').forEach((button) => {
        button.addEventListener('click', () => {
            deleteRoute(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.add-route-stop').forEach((button) => {
        button.addEventListener('click', () => {
            showAddRouteStopForm(Number(button.dataset.routeId));
        });
    });

    container.querySelectorAll('.edit-route-stop').forEach((button) => {
        button.addEventListener('click', () => {
            editRouteStop(
                Number(button.dataset.routeId),
                Number(button.dataset.stopId),
                Number(button.dataset.sequence),
            );
        });
    });

    container.querySelectorAll('.delete-route-stop').forEach((button) => {
        button.addEventListener('click', () => {
            deleteRouteStop(
                Number(button.dataset.routeId),
                Number(button.dataset.stopId),
            );
        });
    });
}

function showRouteForm(route = null) {
    const isEditing = route !== null;

    pageContent.innerHTML = `
        <div class="form-panel">
            <p class="eyebrow">ПЛАНИРОВАНИЕ ПЕРЕВОЗОК</p>
            <h1>${isEditing ? 'Редактирование маршрута' : 'Создание маршрута'}</h1>

            <form id="routeForm" class="data-form">
                <label class="full-width-field">
                    Название маршрута
                    <input type="text"
                        id="routeName"
                        value="${escapeHtml(route?.name ?? '')}"
                        maxlength="150"
                        required>
                </label>

                <label class="full-width-field">
                    Описание
                    <textarea id="routeDescription"
                        rows="4"
                        maxlength="1000">${escapeHtml(route?.description ?? '')}</textarea>
                </label>

                <div id="routeFormError"
                    class="error-message full-width-field"></div>

                <div class="form-actions">
                    <button type="submit" class="primary-button">
                        ${isEditing ? 'Сохранить изменения' : 'Создать маршрут'}
                    </button>

                    <button type="button" class="secondary-button"
                        id="cancelRouteForm">
                        Отмена
                    </button>
                </div>
            </form>
        </div>
    `;

    document
        .getElementById('cancelRouteForm')
        .addEventListener('click', loadRoutes);

    document
        .getElementById('routeForm')
        .addEventListener('submit', async (event) => {
            event.preventDefault();

            const errorElement = document.getElementById('routeFormError');
            errorElement.textContent = '';

            const routeData = {
                name: document.getElementById('routeName').value.trim(),
                description: document
                    .getElementById('routeDescription')
                    .value.trim(),
            };

            try {
                await apiRequest(
                    isEditing ? `/api/routes/${route.id}` : '/api/routes',
                    {
                        method: isEditing ? 'PUT' : 'POST',
                        body: JSON.stringify(routeData),
                    },
                );

                await loadRoutes();
            } catch (error) {
                errorElement.textContent = error.message;
            }
        });
}

async function editRoute(id) {
    try {
        const route = await apiRequest(`/api/routes/${id}`);
        showRouteForm(route);
    } catch (error) {
        alert(`Не удалось загрузить маршрут: ${error.message}`);
    }
}

async function deleteRoute(id) {
    if (!confirm('Вы действительно хотите удалить этот маршрут?')) {
        return;
    }

    try {
        await apiRequest(`/api/routes/${id}`, {
            method: 'DELETE',
        });

        await loadRoutes();
    } catch (error) {
        alert(`Не удалось удалить маршрут: ${error.message}`);
    }
}

async function showAddRouteStopForm(routeId) {
    try {
        const ports = await apiRequest('/api/ports');

        if (!ports || ports.length === 0) {
            alert('Сначала добавьте хотя бы один порт в справочник.');
            return;
        }

        pageContent.innerHTML = `
            <div class="form-panel">
                <p class="eyebrow">НАСТРОЙКА МАРШРУТА</p>
                <h1>Добавление остановки</h1>

                <form id="addRouteStopForm" class="data-form">
                    <label class="full-width-field">
                        Порт
                        <select id="routeStopPortId" required>
                            <option value="">Выберите порт</option>
                            ${ports
                                .map(
                                    (port) => `
                                <option value="${port.id}">
                                    ${escapeHtml(port.name)}
                                    — ${escapeHtml(port.country)}
                                </option>
                            `,
                                )
                                .join('')}
                        </select>
                    </label>

                    <label class="full-width-field">
                        Порядковый номер остановки
                        <input type="number"
                            id="routeStopSequence"
                            min="1"
                            step="1"
                            value="1"
                            required>
                    </label>

                    <div id="routeStopError"
                        class="error-message full-width-field"></div>

                    <div class="form-actions">
                        <button type="submit" class="primary-button">
                            Добавить остановку
                        </button>

                        <button type="button" class="secondary-button"
                            id="cancelAddRouteStop">
                            Отмена
                        </button>
                    </div>
                </form>
            </div>
        `;

        document
            .getElementById('cancelAddRouteStop')
            .addEventListener('click', loadRoutes);

        document
            .getElementById('addRouteStopForm')
            .addEventListener('submit', async (event) => {
                event.preventDefault();

                const errorElement = document.getElementById('routeStopError');

                const portId = Number(
                    document.getElementById('routeStopPortId').value,
                );

                const sequenceNumber = Number(
                    document.getElementById('routeStopSequence').value,
                );

                if (
                    !portId ||
                    !Number.isInteger(sequenceNumber) ||
                    sequenceNumber < 1
                ) {
                    errorElement.textContent =
                        'Выберите порт и укажите корректный порядковый номер.';
                    return;
                }

                try {
                    await apiRequest(`/api/routes/${routeId}/stops`, {
                        method: 'POST',
                        body: JSON.stringify({
                            portId,
                            sequenceNumber,
                        }),
                    });

                    await loadRoutes();
                } catch (error) {
                    errorElement.textContent = error.message;
                }
            });
    } catch (error) {
        alert(`Не удалось загрузить список портов: ${error.message}`);
    }
}

async function editRouteStop(routeId, stopId, currentSequence) {
    const value = prompt(
        'Введите новый порядковый номер остановки:',
        String(currentSequence),
    );

    if (value === null) return;

    const sequenceNumber = Number(value);

    if (!Number.isInteger(sequenceNumber) || sequenceNumber < 1) {
        alert('Порядковый номер должен быть целым положительным числом.');
        return;
    }

    try {
        await apiRequest(`/api/routes/${routeId}/stops/${stopId}`, {
            method: 'PUT',
            body: JSON.stringify({ sequenceNumber }),
        });

        await loadRoutes();
    } catch (error) {
        alert(`Не удалось изменить порядок остановки: ${error.message}`);
    }
}

async function deleteRouteStop(routeId, stopId) {
    if (!confirm('Удалить эту остановку из маршрута?')) {
        return;
    }

    try {
        await apiRequest(`/api/routes/${routeId}/stops/${stopId}`, {
            method: 'DELETE',
        });

        await loadRoutes();
    } catch (error) {
        alert(`Не удалось удалить остановку: ${error.message}`);
    }
}

const tripTypes = {
    Cargo: 'Грузовой',
    Passenger: 'Пассажирский',
    Mixed: 'Смешанный',
};

const tripStatuses = {
    Planned: 'Запланирован',
    Loading: 'Погрузка',
    Ready: 'Готов к отправлению',
    InProgress: 'В пути',
    Delayed: 'Задержан',
    Completed: 'Завершён',
    Cancelled: 'Отменён',
    Interrupted: 'Прерван',
};

function getTripTypeName(type) {
    return tripTypes[type] ?? 'Неизвестно';
}

function getTripStatusName(status) {
    return tripStatuses[status] ?? 'Неизвестно';
}

function toDateTimeLocal(value) {
    if (!value) return '';

    const date = new Date(value);
    const offset = date.getTimezoneOffset() * 60000;

    return new Date(date.getTime() - offset).toISOString().slice(0, 16);
}

function formatTripDate(value) {
    if (!value) return '—';

    return new Date(value).toLocaleString('ru-RU', {
        dateStyle: 'short',
        timeStyle: 'short',
    });
}

async function loadTrips() {
    pageContent.innerHTML = `
        <div class="section-header">
            <div>
                <p class="eyebrow">УПРАВЛЕНИЕ ПЕРЕВОЗКАМИ</p>
                <h1>Рейсы</h1>
                <p>Планирование и контроль выполнения рейсов.</p>
            </div>

            <button class="primary-button" id="addTripButton">
                + Создать рейс
            </button>
        </div>

        <div id="tripsContainer" class="data-container">
            Загрузка данных...
        </div>
    `;

    document
        .getElementById('addTripButton')
        .addEventListener('click', () => showTripForm());

    try {
        const trips = await apiRequest('/api/trips');
        renderTrips(trips);
    } catch (error) {
        const container = document.getElementById('tripsContainer');

        if (container) {
            container.innerHTML = `
                <div class="error-message">
                    Не удалось загрузить рейсы:
                    ${escapeHtml(error.message)}
                </div>
            `;
        }
    }
}

function renderTrips(trips) {
    const container = document.getElementById('tripsContainer');

    if (!container) return;

    if (!trips || trips.length === 0) {
        container.innerHTML = `
            <div class="empty-state">
                <h3>Рейсов пока нет</h3>
                <p>Создайте первый рейс.</p>
            </div>
        `;
        return;
    }

    container.innerHTML = `
        <div class="table-wrapper">
            <table class="data-table">
                <thead>
                    <tr>
                        <th>Номер</th>
                        <th>Судно</th>
                        <th>Маршрут</th>
                        <th>Капитан</th>
                        <th>Отправление</th>
                        <th>Плановое прибытие</th>
                        <th>Тип</th>
                        <th>Статус</th>
                        <th>Действия</th>
                    </tr>
                </thead>

                <tbody>
                    ${trips
                        .map(
                            (trip) => `
                        <tr>
                            <td><strong>${escapeHtml(trip.number)}</strong></td>
                            <td>${escapeHtml(trip.shipName)}</td>
                            <td>${escapeHtml(trip.routeName)}</td>
                            <td>${escapeHtml(trip.captainLogin || 'Не назначен')}</td>
                            <td>${formatTripDate(trip.departureDateTime)}</td>
                            <td>${formatTripDate(trip.plannedArrivalDateTime)}</td>
                            <td>${getTripTypeName(trip.tripType)}</td>
                            <td>
                                <span class="status-label">
                                    ${getTripStatusName(trip.status)}
                                </span>
                            </td>
                            <td class="table-actions">
                                <button class="secondary-button trip-details"
                                    data-id="${trip.id}">
                                    Подробнее
                                </button>

                                ${
                                    trip.status === 'Planned' ||
                                    trip.status === 'Loading'
                                        ? `
                                        <button class="secondary-button edit-trip"
                                            data-id="${trip.id}">
                                            Изменить
                                        </button>
                                    `
                                        : ''
                                }

                                ${
                                    trip.status === 'Planned'
                                        ? `
                                        <button class="primary-button start-loading"
                                            data-id="${trip.id}">
                                            Начать погрузку
                                        </button>
                                    `
                                        : ''
                                }


                                ${
                                    ['Planned', 'Loading'].includes(trip.status)
                                        ? `<button onclick="assignTripCaptain(${trip.id})">
                                        Назначить капитана
                                    </button>`
                                        : ''
                                }

                                ${
                                    trip.status === 'Loading'
                                        ? `<button onclick="markTripReady(${trip.id})">
                                        Подготовить к отправлению
                                    </button>`
                                        : ''
                                }


                                ${
                                    ['Ready', 'InProgress'].includes(
                                        trip.status,
                                    )
                                        ? `
                                        <button class="secondary-button delay-trip"
                                            data-id="${trip.id}">
                                            Задержка
                                        </button>
                                    `
                                        : ''
                                }

                                ${
                                    [
                                        'Planned',
                                        'Loading',
                                        'Ready',
                                        'Delayed',
                                    ].includes(trip.status)
                                        ? `
                                        <button class="danger-button cancel-trip"
                                            data-id="${trip.id}">
                                            Отменить
                                        </button>
                                    `
                                        : ''
                                }
                            </td>
                        </tr>
                    `,
                        )
                        .join('')}
                </tbody>
            </table>
        </div>
    `;

    container.querySelectorAll('.trip-details').forEach((button) => {
        button.addEventListener('click', () => {
            showTripDetails(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.edit-trip').forEach((button) => {
        button.addEventListener('click', () => {
            editTrip(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.start-loading').forEach((button) => {
        button.addEventListener('click', () => {
            startTripLoading(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.delay-trip').forEach((button) => {
        button.addEventListener('click', () => {
            delayTrip(Number(button.dataset.id));
        });
    });

    container.querySelectorAll('.cancel-trip').forEach((button) => {
        button.addEventListener('click', () => {
            cancelTrip(Number(button.dataset.id));
        });
    });
}

async function showTripForm(trip = null) {
    const isEditing = trip !== null;

    try {
        const [ships, routes] = await Promise.all([
            apiRequest('/api/ships'),
            apiRequest('/api/routes'),
        ]);

        const availableShips = ships.filter(
            (ship) =>
                ship.shipStatus === 0 ||
                ship.shipStatus === 'Available' ||
                (isEditing && ship.id === trip.shipId),
        );

        pageContent.innerHTML = `
            <div class="form-panel">
                <p class="eyebrow">УПРАВЛЕНИЕ ПЕРЕВОЗКАМИ</p>
                <h1>${isEditing ? 'Редактирование рейса' : 'Создание рейса'}</h1>

                <form id="tripForm" class="data-form">
                    <label>
                        Номер рейса
                        <input type="text"
                            id="tripNumber"
                            value="${escapeHtml(trip?.number ?? '')}"
                            maxlength="50"
                            required>
                    </label>

                    <label>
                        Тип рейса
                        <select id="tripType" required>
                            <option value="0"
                                ${trip?.tripType === 'Cargo' ? 'selected' : ''}>
                                Грузовой
                            </option>
                            <option value="1"
                                ${trip?.tripType === 'Passenger' ? 'selected' : ''}>
                                Пассажирский
                            </option>
                            <option value="2"
                                ${trip?.tripType === 'Mixed' ? 'selected' : ''}>
                                Смешанный
                            </option>
                        </select>
                    </label>

                    <label>
                        Судно
                        <select id="tripShipId" required>
                            <option value="">Выберите судно</option>
                            ${availableShips
                                .map(
                                    (ship) => `
                                <option value="${ship.id}"
                                    ${trip?.shipId === ship.id ? 'selected' : ''}>
                                    ${escapeHtml(ship.name)}
                                    (${escapeHtml(ship.registrationNumber)})
                                </option>
                            `,
                                )
                                .join('')}
                        </select>
                    </label>

                    <label>
                        Маршрут
                        <select id="tripRouteId" required>
                            <option value="">Выберите маршрут</option>
                            ${routes
                                .map(
                                    (route) => `
                                <option value="${route.id}"
                                    ${trip?.routeId === route.id ? 'selected' : ''}>
                                    ${escapeHtml(route.name)}
                                    (${route.stops?.length ?? 0} остановок)
                                </option>
                            `,
                                )
                                .join('')}
                        </select>
                    </label>

                    <label>
                        Дата и время отправления
                        <input type="datetime-local"
                            id="tripDeparture"
                            value="${toDateTimeLocal(trip?.departureDateTime)}"
                            required>
                    </label>

                    <label>
                        Плановое прибытие
                        <input type="datetime-local"
                            id="tripArrival"
                            value="${toDateTimeLocal(trip?.plannedArrivalDateTime)}"
                            required>
                    </label>

                    <div class="full-width-field">
                        <p class="form-hint">
                            Капитана можно будет назначить после создания рейса.
                        </p>
                    </div>

                    <div id="tripFormError"
                        class="error-message full-width-field"></div>

                    <div class="form-actions">
                        <button type="submit" class="primary-button">
                            ${isEditing ? 'Сохранить изменения' : 'Создать рейс'}
                        </button>

                        <button type="button" class="secondary-button"
                            id="cancelTripForm">
                            Отмена
                        </button>
                    </div>
                </form>
            </div>
        `;

        document
            .getElementById('cancelTripForm')
            .addEventListener('click', loadTrips);

        document
            .getElementById('tripForm')
            .addEventListener('submit', async (event) => {
                event.preventDefault();

                const errorElement = document.getElementById('tripFormError');
                errorElement.textContent = '';

                const departureValue =
                    document.getElementById('tripDeparture').value;

                const arrivalValue =
                    document.getElementById('tripArrival').value;

                if (!departureValue || !arrivalValue) {
                    errorElement.textContent =
                        'Укажите даты отправления и прибытия.';
                    return;
                }

                const departure = new Date(departureValue);
                const arrival = new Date(arrivalValue);

                if (arrival <= departure) {
                    errorElement.textContent =
                        'Плановое прибытие должно быть позже отправления.';
                    return;
                }

                const routeId = Number(
                    document.getElementById('tripRouteId').value,
                );

                const selectedRoute = routes.find(
                    (route) => route.id === routeId,
                );

                if (
                    !selectedRoute ||
                    !selectedRoute.stops ||
                    selectedRoute.stops.length < 2
                ) {
                    errorElement.textContent =
                        'Для рейса выберите маршрут минимум с двумя остановками.';
                    return;
                }

                const tripData = {
                    number: document.getElementById('tripNumber').value.trim(),
                    shipId: Number(document.getElementById('tripShipId').value),
                    routeId,
                    departureDateTime: departure.toISOString(),
                    plannedArrivalDateTime: arrival.toISOString(),
                    tripType: Number(document.getElementById('tripType').value),
                };

                if (!tripData.number || !tripData.shipId) {
                    errorElement.textContent =
                        'Заполните номер рейса и выберите судно.';
                    return;
                }

                try {
                    await apiRequest(
                        isEditing ? `/api/trips/${trip.id}` : '/api/trips',
                        {
                            method: isEditing ? 'PUT' : 'POST',
                            body: JSON.stringify(tripData),
                        },
                    );

                    await loadTrips();
                } catch (error) {
                    errorElement.textContent = error.message;
                }
            });
    } catch (error) {
        pageContent.innerHTML = `
            <div class="error-message">
                Не удалось подготовить форму рейса:
                ${escapeHtml(error.message)}
            </div>
            <button class="secondary-button" id="backToTrips">
                Назад
            </button>
        `;

        document
            .getElementById('backToTrips')
            .addEventListener('click', loadTrips);
    }
}

async function editTrip(id) {
    try {
        const trip = await apiRequest(`/api/trips/${id}`);
        showTripForm(trip);
    } catch (error) {
        alert(`Не удалось загрузить рейс: ${error.message}`);
    }
}

async function showTripDetails(id) {
    try {
        const trip = await apiRequest(`/api/trips/${id}`);

        pageContent.innerHTML = `
            <div class="form-panel">
                <p class="eyebrow">ИНФОРМАЦИЯ О ПЕРЕВОЗКЕ</p>
                <h1>Рейс ${escapeHtml(trip.number)}</h1>

                <div class="trip-detail-grid">
                    <div>
                        <span>Судно</span>
                        <strong>${escapeHtml(trip.shipName)}</strong>
                    </div>
                    <div>
                        <span>Маршрут</span>
                        <strong>${escapeHtml(trip.routeName)}</strong>
                    </div>
                    <div>
                        <span>Капитан</span>
                        <strong>${escapeHtml(trip.captainLogin || 'Не назначен')}</strong>
                    </div>
                    <div>
                        <span>Тип рейса</span>
                        <strong>${getTripTypeName(trip.tripType)}</strong>
                    </div>
                    <div>
                        <span>Статус</span>
                        <strong>${getTripStatusName(trip.status)}</strong>
                    </div>
                    <div>
                        <span>Отправление</span>
                        <strong>${formatTripDate(trip.departureDateTime)}</strong>
                    </div>
                    <div>
                        <span>Плановое прибытие</span>
                        <strong>${formatTripDate(trip.plannedArrivalDateTime)}</strong>
                    </div>
                    <div>
                        <span>Фактическое прибытие</span>
                        <strong>${formatTripDate(trip.actualArrivalDateTime)}</strong>
                    </div>
                </div>

                <h3>Остановки маршрута</h3>
                <div class="trip-timeline">
                    ${
                        (trip.stops || [])
                            .slice()
                            .sort((a, b) => a.sequenceNumber - b.sequenceNumber)
                            .map(
                                (stop) => `
                            <div class="trip-timeline-item">
                                <span class="route-stop-number">
                                    ${stop.sequenceNumber}
                                </span>
                                <strong>${escapeHtml(stop.portName)}</strong>
                            </div>
                        `,
                            )
                            .join('') || '<p>Остановки не указаны.</p>'
                    }
                </div>

                <h3>Регистрации движения</h3>
                <div class="trip-movements">
                    ${
                        (trip.movements || [])
                            .map(
                                (movement) => `
                        <div class="trip-movement">
                            <strong>${escapeHtml(movement.eventType)}</strong>
                            <span>${escapeHtml(movement.portName)}</span>
                            <span>${formatTripDate(movement.dateTime)}</span>
                            <p>${escapeHtml(movement.comment || '')}</p>
                        </div>
                    `,
                            )
                            .join('') || '<p>Регистраций движения пока нет.</p>'
                    }
                </div>

                <div class="form-actions">
                    <button class="secondary-button" id="backToTripList">
                        Назад к рейсам
                    </button>
                </div>
            </div>
        `;

        document
            .getElementById('backToTripList')
            .addEventListener('click', loadTrips);
    } catch (error) {
        alert(`Не удалось загрузить информацию о рейсе: ${error.message}`);
    }
}

async function startTripLoading(id) {
    if (!confirm('Начать погрузку по этому рейсу?')) return;

    try {
        await apiRequest(`/api/trips/${id}/loading`, {
            method: 'POST',
        });

        await loadTrips();
    } catch (error) {
        alert(`Не удалось начать погрузку: ${error.message}`);
    }
}

async function delayTrip(id) {
    const comment = prompt('Укажите причину задержки:');

    if (comment === null) return;

    try {
        await apiRequest(`/api/trips/${id}/delay`, {
            method: 'POST',
            body: JSON.stringify({ comment }),
        });

        await loadTrips();
    } catch (error) {
        alert(`Не удалось зарегистрировать задержку: ${error.message}`);
    }
}

async function cancelTrip(id) {
    if (
        !confirm(
            'Отменить этот рейс? Отменённый рейс нельзя будет вернуть в работу.',
        )
    ) {
        return;
    }

    try {
        await apiRequest(`/api/trips/${id}/cancel`, {
            method: 'POST',
        });

        await loadTrips();
    } catch (error) {
        alert(`Не удалось отменить рейс: ${error.message}`);
    }
}

loginForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    loginError.textContent = '';

    const login = document.getElementById('username').value.trim();
    const password = document.getElementById('password').value;

    try {
        await apiRequest('/api/auth/login', {
            method: 'POST',
            body: JSON.stringify({ login, password }),
        });

        await loadCurrentUser();
    } catch (error) {
        loginError.textContent = error.message;
    }
});

document.getElementById('logoutButton').addEventListener('click', async () => {
    try {
        await apiRequest('/api/auth/logout', {
            method: 'POST',
        });
    } catch (error) {
        console.error('Ошибка выхода:', error);
    }

    currentUser = null;
    appScreen.classList.add('hidden');
    loginScreen.classList.remove('hidden');
    loginForm.reset();
});

(async function initialize() {
    try {
        await loadCurrentUser();
    } catch {
        loginScreen.classList.remove('hidden');
        appScreen.classList.add('hidden');
    }
})();

async function assignTripCaptain(tripId) {
    try {
        const captains = await apiRequest('/api/users/captains');

        if (!captains || captains.length === 0) {
            alert('Нет активных капитанов для назначения.');
            return;
        }

        const options = captains
            .map(
                (captain, index) =>
                    `${index + 1}. ${captain.login} (ID: ${captain.id})`,
            )
            .join('\n');

        const answer = prompt(
            `Выберите капитана, введя его номер:\n\n${options}`,
        );

        if (answer === null) {
            return;
        }

        const selectedIndex = Number(answer) - 1;

        if (
            !Number.isInteger(selectedIndex) ||
            selectedIndex < 0 ||
            selectedIndex >= captains.length
        ) {
            alert('Некорректный номер капитана.');
            return;
        }

        const captain = captains[selectedIndex];

        await apiRequest(`/api/trips/${tripId}/captain`, {
            method: 'PUT',
            body: JSON.stringify({
                captainId: captain.id,
            }),
        });

        alert(`Капитан ${captain.login} назначен на рейс.`);
        await loadTrips();
    } catch (error) {
        alert(error.message);
    }
}

async function markTripReady(tripId) {
    try {
        await apiRequest(`/api/trips/${tripId}/ready`, {
            method: 'POST',
        });

        alert('Рейс подготовлен к отправлению.');
        await loadTrips();
    } catch (error) {
        alert(error.message);
    }
}

const cargoOperationTypes = {
    Loading: 'Погрузка',
    Unloading: 'Выгрузка',
};

async function loadCargoOperations() {
    try {
        const operations = await apiRequest('/api/cargo-operations');
        renderCargoOperations(operations);
    } catch (error) {
        pageContent.innerHTML = `
            <div class="error-message">
                Не удалось загрузить грузовые операции:
                ${escapeHtml(error.message)}
            </div>
        `;
    }
}

function renderCargoOperations(operations) {
    pageContent.innerHTML = `
        <div class="section-heading">
            <div>
                <h2>Грузовые операции</h2>
                <p>Регистрация погрузки и выгрузки грузов.</p>
            </div>
            <button class="primary-button"
                onclick="showCargoOperationForm()">
                + Добавить операцию
            </button>
        </div>

        <div class="table-container">
            <table>
                <thead>
                    <tr>
                        <th>Рейс</th>
                        <th>Наименование груза</th>
                        <th>Количество</th>
                        <th>Единица</th>
                        <th>Операция</th>
                        <th>Дата и время</th>
                    </tr>
                </thead>
                <tbody>
                    ${
                        operations.length
                            ? operations
                                  .map(
                                      (operation) => `
                            <tr>
                                <td>${escapeHtml(operation.tripNumber)}</td>
                                <td>${escapeHtml(operation.cargoName)}</td>
                                <td>${operation.quantity}</td>
                                <td>${escapeHtml(operation.unit)}</td>
                                <td>
                                    <span class="status-badge">
                                        ${
                                            cargoOperationTypes[
                                                operation.operationType
                                            ] ||
                                            escapeHtml(operation.operationType)
                                        }
                                    </span>
                                </td>
                                <td>${formatTripDate(operation.dateTime)}</td>
                            </tr>
                        `,
                                  )
                                  .join('')
                            : `
                            <tr>
                                <td colspan="6" class="empty-state">
                                    Грузовых операций пока нет.
                                </td>
                            </tr>
                        `
                    }
                </tbody>
            </table>
        </div>
    `;
}

async function showCargoOperationForm() {
    try {
        const trips = await apiRequest('/api/trips');

        const availableTrips = trips.filter(
            (trip) =>
                ['Cargo', 'Mixed'].includes(trip.tripType) &&
                ['Loading', 'InProgress'].includes(trip.status),
        );

        if (!availableTrips.length) {
            alert(
                'Нет рейсов, для которых сейчас разрешены грузовые операции. ' +
                    'Нужен грузовой или смешанный рейс в статусе «Погрузка» или «В пути».',
            );
            return;
        }

        pageContent.innerHTML = `
            <div class="form-container">
                <div class="section-heading">
                    <div>
                        <h2>Новая грузовая операция</h2>
                        <p>Заполните информацию о перемещении груза.</p>
                    </div>
                </div>

                <form id="cargoOperationForm" class="data-form">
                    <label>
                        Рейс
                        <select name="tripId" required>
                            ${availableTrips
                                .map(
                                    (trip) => `
                                <option value="${trip.id}">
                                    ${escapeHtml(trip.number)}
                                    — ${escapeHtml(trip.shipName)}
                                    (${
                                        trip.status === 'Loading'
                                            ? 'Погрузка'
                                            : 'В пути'
                                    })
                                </option>
                            `,
                                )
                                .join('')}
                        </select>
                    </label>

                    <label>
                        Наименование груза
                        <input name="cargoName"
                            type="text"
                            placeholder="Например, контейнеры"
                            required>
                    </label>

                    <label>
                        Количество
                        <input name="quantity"
                            type="number"
                            min="0.001"
                            step="0.001"
                            placeholder="Например, 25"
                            required>
                    </label>

                    <label>
                        Единица измерения
                        <input name="unit"
                            type="text"
                            placeholder="Например, тонн"
                            required>
                    </label>

                    <label>
                        Тип операции
                        <select name="operationType" required>
                            <option value="0">Погрузка</option>
                            <option value="1">Выгрузка</option>
                        </select>
                    </label>

                    <div class="form-actions">
                        <button type="submit" class="primary-button">
                            Зарегистрировать
                        </button>
                        <button type="button" class="secondary-button"
                            onclick="loadCargoOperations()">
                            Отмена
                        </button>
                    </div>
                </form>
            </div>
        `;

        document
            .getElementById('cargoOperationForm')
            .addEventListener('submit', saveCargoOperation);
    } catch (error) {
        alert('Не удалось подготовить форму: ' + error.message);
    }
}

async function saveCargoOperation(event) {
    event.preventDefault();

    const form = event.target;
    const formData = new FormData(form);

    const operation = {
        tripId: Number(formData.get('tripId')),
        cargoName: formData.get('cargoName').trim(),
        quantity: Number(formData.get('quantity')),
        unit: formData.get('unit').trim(),
        operationType: Number(formData.get('operationType')),
    };

    try {
        await apiRequest('/api/cargo-operations', {
            method: 'POST',
            body: JSON.stringify(operation),
        });

        alert('Грузовая операция успешно зарегистрирована.');
        await loadCargoOperations();
    } catch (error) {
        alert('Не удалось зарегистрировать операцию: ' + error.message);
    }
}
