import { createContext, ReactNode, useCallback, useContext, useMemo, useState } from 'react';

export type Lang = 'en' | 'uk';
export type Vars = Record<string, string | number>;

const STORAGE_KEY = 'mercurius-lang';
const LOCALES: Record<Lang, string> = { en: 'en-US', uk: 'uk-UA' };

// Module‑level language store – synced by LangProvider so getLocale()/getLang()
// outside React render react to the current language.
let currentLang: Lang = (() => {
  try { return localStorage.getItem(STORAGE_KEY) === 'uk' ? 'uk' : 'en'; } catch { return 'en'; }
})();

function setCurrentLang(lang: Lang) {
  currentLang = lang;
  try { localStorage.setItem(STORAGE_KEY, lang); } catch {}
}

function translate(lang: Lang, key: string, vars?: Vars): string {
  const dict = lang === 'uk' ? uk : en;
  let result = (dict as Record<string, string>)[key] ?? key;
  if (vars) {
    const strVars: Record<string, string> = {};
    for (const [k, v] of Object.entries(vars)) strVars[k] = String(v);
    result = result.replace(/{(\w+)}/g, (match: string, key: string) => (key in strVars ? strVars[key] : match));
  }
  return result;
}

// ---------------------------------------------------------------------------
// Dictionaries – English is the identity map (keys ARE English). Ukrainian
// contains all translations. Missing uk keys fall back to the English key.
// ---------------------------------------------------------------------------

const en: Record<string, string> = {
  // @__ENGLISH_KEYS_PLACEHOLDER@ – will be expanded by the build step
  // (see script that injects the full en dictionary from App.tsx keys).
};

const uk: Record<string, string> = {
  '{n} active projects': '{n} активних проєктів',
  '{n} active projects need your attention': '{n} активних проєктів потребують вашої уваги',
  '{n} clients': '{n} клієнтів',
  '{n} hours left to reach your goal': 'залишилось {n} годин до вашої цілі',
  '{n} invoices': '{n} рахунків',
  '{n} line items': '{n} позицій',
  '{n} members': '{n} учасників',
  '{n} of {m} milestones completed': 'виконано {n} з {m} етапів',
  '{n} projects': '{n} проєктів',
  '{n} proposals': '{n} пропозицій',
  '+380... (with country code)': '+380... (з кодом країни)',
  'Accept': 'Прийняти',
  'ACTION': 'ДІЯ',
  'Actions': 'Дії',
  'Actions for {name}': 'Дії для {name}',
  'ACTIVE PROJECTS': 'АКТИВНІ ПРОЄКТИ',
  'Add client': 'Додати клієнта',
  'Add entry': 'Додати запис',
  'Add expense': 'Додати витрату',
  'Add line item': 'Додати позицію',
  'Add milestone': 'Додати етап',
  'Add payment': 'Додати платіж',
  'Add project': 'Додати проєкт',
  'All categories': 'Усі категорії',
  'All invoices': 'Усі рахунки',
  'All projects': 'Усі проєкти',
  'all time': 'за весь час',
  'All types': 'Усі типи',
  'AMOUNT': 'СУМА',
  'Amount due {amount}.': 'Заборгованість {amount}.',
  'Amount, $': 'Сума, $',
  'AN EXPENSE TIED TO A PROJECT AFFECTS ITS MARGIN.': 'ВИТРАТА, ПРИВ’ЯЗАНА ДО ПРОЄКТУ, ВПЛИВАЄ НА ЙОГО МАРЖУ.',
  'Assign executor': 'Призначити виконавця',
  'Assigned projects': 'Призначені проєкти',
  'Authorization': 'Авторизація',
  'BILLABLE': 'ОПЛАЧУВАНЕ',
  'Billing type': 'Тип оплати',
  'BotFather token': 'Токен BotFather',
  'budget': 'бюджет',
  'Budget / period amount, $': 'Бюджет / сума за період, $',
  'Cancel': 'Скасувати',
  'category': 'категорія',
  'Chat settings': 'Налаштування чату',
  'Checking:': 'Перевірка:',
  'client': 'клієнт',
  'CLIENT AND PROJECT': 'КЛІЄНТ І ПРОЄКТ',
  'Client': 'Клієнт',
  'Client inbox': 'Вхідні клієнта',
  'CLIENT INFORMATION': 'ІНФОРМАЦІЯ ПРО КЛІЄНТА',
  'Client menu {name}': 'Меню клієнта {name}',
  'Client name': 'Назва клієнта',
  'Client or company name': 'Ім’я клієнта або назва компанії',
  'Client rate, $/hr': 'Ставка клієнта, $/год',
  'Clients': 'Клієнти',
  'Close': 'Закрити',
  'Close menu': 'Закрити меню',
  'company': 'компанія',
  'CONNECT A TELEGRAM BOT SO CLIENTS CAN REGISTER AND OPEN CONVERSATIONS IN THE CRM INBOX.': 'ПІДКЛЮЧІТЬ ТЕЛЕГРАМ-БОТА, ЩОБ КЛІЄНТИ МОГЛИ РЕЄСТРУВАТИСЯ ТА ВІДКРИВАТИ РОЗМОВИ У ВХІДНИХ CRM.',
  'Connect bot': 'Підключити бота',
  'CONTACT': 'КОНТАКТ',
  'Contacts, projects and payments - all in one place.': 'Контакти, проєкти та платежі — усе в одному місці.',
  'Continue in demo mode': 'Продовжити в демо-режимі',
  'Convert': 'Конвертувати',
  'Copy link': 'Копіювати посилання',
  'Copy link for the client': 'Копіювати посилання для клієнта',
  'Cost rate, $/hr': 'Собівартість, $/год',
  'Create a proposal or change the filter.': 'Створіть пропозицію або змініть фільтр.',
  'Create draft': 'Створити чернетку',
  'Create invoice': 'Створити рахунок',
  'Create link': 'Створити посилання',
  'Create project': 'Створити проєкт',
  'Create proposal': 'Створити пропозицію',
  'Create account': 'Створити акаунт',
  'Creating:': 'Створення:',
  
  'CURRENT TIMER': 'ПОТОЧНИЙ ТАЙМЕР',
  'DAILY AVERAGE': 'ЩОДЕННИЙ СЕРЕДНІЙ',
  'date': 'дата',
  'Deadline': 'Дедлайн',
  'DEBT': 'БОРГ',
  'Dec': 'Гру',
  'Decline': 'Відхилити',
  'Delete': 'Видалити',
  'Delete client "{name}"?': 'Видалити клієнта "{name}"?',
  'Delete expense "{name}"?': 'Видалити витрату "{name}"?',
  'Delete line item {n}': 'Видалити позицію {n}',
  'Delete project': 'Видалити проєкт',
  'Delete project "{name}"? Related records will be deleted as well.': 'Видалити проєкт "{name}"? Пов’язані записи також буде видалено.',
  'DEMO DATA – STORED IN YOUR BROWSER': 'ДЕМО-ДАНІ — ЗБЕРІГАЮТЬСЯ У ВАШОМУ БРАУЗЕРІ',
  'DESCRIPTION': 'ОПИС',
  'Disconnect': 'Від’єднати',
  'Disconnect the Telegram bot from this workspace?': 'Від’єднати Телеграм-бота від цього робочого простору?',
  'Disconnect the Telegram client from this project?': 'Від’єднати Телеграм-клієнта від цього проєкту?',
  'Dismiss message': 'Відхилити повідомлення',
  'Display currency': 'Валюта відображення',
  'due': 'термін',
  'Due {date}': 'Термін {date}',
  'Due date': 'Дата оплати',
  'e.g. cloud hosting': 'напр. хмарний хостинг',
  'e.g. project deposit': 'напр. депозит за проєкт',
  'e.g. website for a coffee shop': 'напр. сайт для кав’ярні',
  'e.g. website refresh': 'напр. оновлення сайту',
  'Edit': 'Редагувати',
  'Edit details': 'Редагувати деталі',
  'email': 'email',
  'Estimates for client work - an accepted proposal becomes a project with milestones.': 'Оцінки для роботи з клієнтами — прийнята пропозиція стає проєктом з етапами.',
  'Executor': 'Виконавець',
  'Expense date': 'Дата витрати',
  'Export CSV': 'Експорт CSV',
  'Export invoices': 'Експорт рахунків',
  'Failed to load the workspace': 'Не вдалося завантажити робочий простір',
  'Find a client...': 'Знайти клієнта...',
  'First name': 'Ім’я',
  'Fixed': 'Фіксована',
  'for selected period': 'за обраний період',
  'From': 'Від',
  'Full access to projects, clients, invoices and settings.': 'Повний доступ до проєктів, клієнтів, рахунків і налаштувань.',
  'General expense': 'Загальна витрата',
  'Go to team': 'Перейти до команди',
  'GREAT WORK. KEEP GOING!': 'ЧУДОВА РОБОТА. ТАК ТРИМАТИ!',
  'Hour limit': 'Ліміт годин',
  'Hourly': 'Погодинна',
  'HOURLY RATE IS NOT SET FOR THIS PROJECT.': 'ПОГОДИННА СТАВКА НЕ ВСТАНОВЛЕНА ДЛЯ ЦЬОГО ПРОЄКТУ.',
  'Hourly rate, $': 'Погодинна ставка, $',
  'HOURS': 'ГОДИНИ',
  'Hours': 'Години',
  'IN DEMO MODE MESSAGES ARE STORED ONLY IN THIS BROWSER. SIGN IN VIA API TO SET UP A BOT.': 'У ДЕМО-РЕЖИМІ ПОВІДОМЛЕННЯ ЗБЕРІГАЮТЬСЯ ЛИШЕ В ЦЬОМУ БРАУЗЕРІ. УВІЙДІТЬ ЧЕРЕЗ API, ЩОБ НАЛАШТУВАТИ БОТА.',
  'Invitation email': 'Email для запрошення',
  'Invitation token': 'Токен запрошення',
  'INVITE A MANAGER OR AN EXECUTOR. ACCESS TO PROJECTS AND AMOUNTS IS DETERMINED BY THE ROLE.': 'ЗАПРОСІТЬ МЕНЕДЖЕРА АБО ВИКОНАВЦЯ. ДОСТУП ДО ПРОЄКТІВ І СУМ ВИЗНАЧАЄТЬСЯ РОЛЛЮ.',
  'Invite member': 'Запросити учасника',
  'invoice': 'рахунок',
  'Invoice amount: {amount}.': 'Сума рахунку: {amount}.',
  'Invoice for milestone "{name}"': 'Рахунок за етап "{name}"',
  'Invoice from hours': 'Рахунок за годинами',
  'ISSUED': 'ВИСТАВЛЕНО',
  'Last name': 'Прізвище',
  'Leave empty to keep unchanged': 'Залиште порожнім, щоб не змінювати',
  'LIFETIME REVENUE': 'ЗАГАЛЬНИЙ ДОХІД',
  'limit': 'ліміт',
  'LINE ITEMS': 'ПОЗИЦІЇ',
  'Log time': 'Облік часу',
  'Login': 'Логін',
  'Made for independent work': 'Для незалежної роботи',
  'Main menu': 'Головне меню',
  'Manager': 'Менеджер',
  'Manages clients, projects, invoices and members.': 'Керує клієнтами, проєктами, рахунками та учасниками.',
  'Mark as completed': 'Позначити як виконане',
  'Metrics for {period}': 'Показники за {period}',
  'Milestone name': 'Назва етапу',
  'name': 'назва',
  'New invoice': 'Новий рахунок',
  'New message': 'Нове повідомлення',
  'New password': 'Новий пароль',
  'New project': 'Новий проєкт',
  'New proposal': 'Нова пропозиція',
  'NO CONFIRMED HOURS FOR AN HOURLY PROJECT.': 'НЕМАЄ ПІДТВЕРДЖЕНИХ ГОДИН ДЛЯ ПОГОДИННОГО ПРОЄКТУ.',
  'No proposals found': 'Пропозицій не знайдено',
  'NOT ENOUGH PERMISSIONS': 'НЕДОСТАТНЬО ПРАВ',
  'note': 'нотатка',
  'NUMBER': 'НОМЕР',
  'Open menu': 'Відкрити меню',
  'Open project': 'Відкрити проєкт',
  'Optional': 'Необов’язково',
  'Owner': 'Власник',
  'Paid': 'Оплачено',
  'Paid {amount}': 'Сплачено {amount}',
  'Password': 'Пароль',
  'Payment date': 'Дата платежу',
  'Payment for {number}': 'Платіж за {number}',
  'Phone': 'Телефон',
  'PICK A PROJECT AND START THE TIMER': 'ВИБЕРІТЬ ПРОЄКТ І ЗАПУСТІТЬ ТАЙМЕР',
  'Progress': 'Прогрес',
  'project': 'проєкт',
  'Project': 'Проєкт',
  'Project chat': 'Чат проєкту',
  'Project chats': 'Чати проєктів',
  'Project name': 'Назва проєкту',
  'Projects': 'Проєкти',
  'Projects you have been added to are shown here.': 'Тут показані проєкти, до яких вас додано.',
  'PROPOSAL': 'ПРОПОЗИЦІЯ',
  'Proposal name': 'Назва пропозиції',
  'Proposals': 'Пропозиції',
  'PROTECT FINANCIAL INFORMATION BY GIVING EVERYONE ONLY THE ACCESS LEVEL THEY NEED.': 'ЗАХИЩУЙТЕ ФІНАНСОВУ ІНФОРМАЦІЮ, НАДАЮЧИ КОЖНОМУ ЛИШЕ НЕОБХІДНИЙ РІВЕНЬ ДОСТУПУ.',
  'Quantity': 'Кількість',
  'rate': 'ставка',
  'READY TO WORK TOGETHER?': 'ГОТОВІ ПРАЦЮВАТИ РАЗОМ?',
  'Remove access for member "{name}"? They will be removed from the team and projects, but time entries are kept.': 'Забрати доступ учасника "{name}"? Його буде видалено з команди та проєктів, але записи часу збережуться.',
  'Rename': 'Перейменувати',
  'Retainer': 'Абонемент',
  'RIGHT NOW THE WORKSPACE ONLY HAS YOU. ADD MEMBERS WHEN YOU ARE READY TO COLLABORATE.': 'ЗАРАЗ У РОБОЧОМУ ПРОСТОРІ ЛИШЕ ВИ. ДОДАЙТЕ УЧАСНИКІВ, КОЛИ БУДЕТЕ ГОТОВІ ДО СПІВПРАЦІ.',
  'role': 'роль',
  'ROLES AND ACCESS': 'РОЛІ ТА ДОСТУП',
  'Save': 'Зберегти',
  'Save entry': 'Зберегти запис',
  'Save expense': 'Зберегти витрату',
  'Save payment': 'Зберегти платіж',
  'Save rates': 'Зберегти ставки',
  'Saving:': 'Збереження:',
  'Search chats...': 'Пошук чатів...',
  'Search project or client...': 'Пошук проєкту або клієнта...',
  'Search proposal or client...': 'Пошук пропозиції або клієнта...',
  'Send': 'Надіслати',
  'Send invitation': 'Надіслати запрошення',
  'Send message': 'Надіслати повідомлення',
  'SIGN IN FAILED': 'НЕ ВДАЛОСЯ УВІЙТИ',
  'Sign out': 'Вийти',
  'Sign out of account': 'Вийти з акаунта',
  'SOLO MODE': 'СОЛО-РЕЖИМ',
  'Start': 'Старт',
  'Status': 'Статус',
  'Stop': 'Стоп',
  'Switch language': 'Змінити мову',
  'Switch to dark theme': 'Увімкнути темну тему',
  'Switch to light theme': 'Увімкнути світлу тему',
  'Dark theme': 'Темна тема',
  'Light theme': 'Світла тема',
  'Target deadline': 'Цільовий дедлайн',
  'TEAM MEMBERS WORK IN A SHARED SPACE WITH ACCESS BASED ON THEIR ROLE.': 'УЧАСНИКИ КОМАНДИ ПРАЦЮЮТЬ У СПІЛЬНОМУ ПРОСТОРІ З ДОСТУПОМ ЗАЛЕЖНО ВІД РОЛІ.',
  'TEAM WORKSPACE': 'РОБОЧИЙ ПРОСТІР КОМАНДИ',
  'Telegram bot token': 'Токен Телеграм-бота',
  'TELEGRAM FOR YOUR WORKSPACE': 'ТЕЛЕГРАМ ДЛЯ ВАШОГО РОБОЧОГО ПРОСТОРУ',
  'TELEGRAM IS UNAVAILABLE IN DEMO MODE': 'ТЕЛЕГРАМ НЕДОСТУПНИЙ У ДЕМО-РЕЖИМІ',
  'THE ACTION COULD NOT BE COMPLETED.': 'НЕ ВДАЛОСЯ ВИКОНАТИ ДІЮ.',
  'THE INVOICE IS CREATED AS A DRAFT. YOU CAN SEND IT TO THE CLIENT LATER.': 'РАХУНОК СТВОРЕНО ЯК ЧЕРНЕТКУ. ВИ МОЖЕТЕ НАДІСЛАТИ ЙОГО КЛІЄНТУ ПІЗНІШЕ.',
  'THE NEW PROJECT WILL BE CREATED WITH THE "DISCUSSION" STATUS.': 'НОВИЙ ПРОЄКТ БУДЕ СТВОРЕНО ЗІ СТАТУСОМ "ОБГОВОРЕННЯ".',
  'THE TIMER WILL RESUME AFTER A PAGE REFRESH.': 'ТАЙМЕР ПРОДОВЖИТЬ РОБОТУ ПІСЛЯ ОНОВЛЕННЯ СТОРІНКИ.',
  'This section is available only to workspace owners and managers.': 'Цей розділ доступний лише власникам і менеджерам робочого простору.',
  'THIS WEEK': 'ЦЬОГО ТИЖНЯ',
  'Time is tracked automatically': 'Час відстежується автоматично',
  'To': 'До',
  'TOTAL': 'РАЗОМ',
  'Try again': 'Спробувати ще раз',
  'type': 'тип',
  'Type a message...': 'Введіть повідомлення...',
  'Unit price, $': 'Ціна за одиницю, $',
  'Update bot': 'Оновити бота',
  'view': 'перегляд',
  'View card': 'Переглянути картку',
  'Weekly plan': 'Тижневий план',
  'WHAT ARE YOU WORKING ON?': 'НАД ЧИМ ВИ ПРАЦЮЄТЕ?',
  'What was done?': 'Що було зроблено?',
  'Work description': 'Опис роботи',
  'Works only with assigned projects, time and chats.': 'Працює лише з призначеними проєктами, часом і чатами.',
  'WORKSPACE': 'РОБОЧИЙ ПРОСТІР',
  'Workspace name': 'Назва робочого простору',
  'YOUR WORKSPACE': 'ВАШ РОБОЧИЙ ПРОСТІР',
  'Discussion': 'Обговорення',
  'In Progress': 'В роботі',
  'In Review': 'На перевірці',
  'Completed': 'Завершено',
  'Draft': 'Чернетка',
  'Sent': 'Надіслано',
  'Accepted': 'Прийнято',
  'Declined': 'Відхилено',
  'Converted': 'Конвертовано',
  'Kanban': 'Канбан',
  'List': 'Список',
  'Calendar': 'Календар',
  'Timesheet': 'Табель',
  'Dashboard': 'Панель',
  'Finance': 'Фінанси',
  'Team': 'Команда',
  'Time': 'Час',
  'Chats': 'Чати',
  'Invoices': 'Рахунки',
  'Expenses': 'Витрати',
  'Settings': 'Налаштування',
  'Week': 'Тиждень',
  'Month': 'Місяць',
  'Quarter': 'Квартал',
  'Mon': 'Пн',
  'Tue': 'Вт',
  'Wed': 'Ср',
  'Thu': 'Чт',
  'Fri': 'Пт',
  'Sat': 'Сб',
  'Sun': 'Нд',
  'Monday': 'Понеділок',
  'Tuesday': 'Вівторок',
  'Wednesday': 'Середа',
  'Thursday': 'Четвер',
  'Friday': 'П’ятниця',
  'Jan': 'Січ',
  'Feb': 'Лют',
  'Mar': 'Бер',
  'Apr': 'Кві',
  'May': 'Тра',
  'Jun': 'Чер',
  'Jul': 'Лип',
  'Aug': 'Сер',
  'Sep': 'Вер',
  'Oct': 'Жов',
  'Nov': 'Лис',
   'Your work week — short and to the point.': 'Ваш робочий тиждень — коротко і по суті.',
'Awaiting payment': 'Очікує оплати',
'Revenue trend': 'Динаміка доходу',
'Revenue': 'Дохід',
'Expected': 'Очікується',
'Active invoices': 'Активні рахунки',
'Payments received': 'Отримані платежі',
'Remind the client': 'Нагадати клієнту',
'Overdue debt': 'Прострочена заборгованість',
'A clear picture of revenue, expected payments, invoices and expenses.': 'Чітка картина доходів, очікуваних платежів, рахунків і витрат.',
'MONEY & INVOICES': 'ГРОШІ ТА РАХУНКИ',
'Workspace': 'Робочий простір',
'No expenses for this period': 'Немає витрат за цей період',
'Add an expense or change the filters.': 'Додайте витрату або змініть фільтри.',
'DATE': 'ДАТА',
'Category': 'Категорія',
'Active': 'Активний',
'Work solo or invite your team.': 'Працюйте самостійно або запросіть команду.',
'Workspace members': 'Учасники робочого простору',
'Client inboxes from Telegram and project discussions.': 'Вхідні від клієнтів із Telegram і обговорення проєктів.',
'From the first conversation to a finished project.': 'Від першої розмови до завершеного проєкту.',
'Contacts, projects and payments — all in one place.': 'Контакти, проєкти та платежі — все в одному місці.',
'CLIENT': 'КЛІЄНТ',
'This week': 'Цього тижня',
'Upcoming deadlines': 'Найближчі дедлайни',
'Time for focused work': 'Час для зосередженої роботи',
'Logged time': 'Зафіксований час',
'Uninvoiced hours': 'Невиставлені години',
'PROJECT': 'ПРОЄКТ',
'Over the last 5 days': 'За останні 5 днів',
'TIME TRACKING': 'ОБЛІК ЧАСУ',
'Estimates for client work — an accepted proposal becomes a project with milestones.': 'Кошториси для клієнтських робіт — прийнята пропозиція стає проєктом із етапами.',
'DEADLINE': 'ДЕДЛАЙН',
'New expense': 'Нова витрата',
'New time entry': 'Новий запис часу',
'Date': 'Дата',
'Company': 'Компанія',
'New client': 'Новий клієнт',
'Line items': 'Позиції',
'Name': 'Назва',
'Total': 'Разом',
'Add line items; their amounts will become milestones of a fixed-price project.': 'Додайте позиції; їхні суми стануть етапами проєкту з фіксованою ціною.',
'Create your workspace': 'Створіть свій робочий простір',
'Start tracking clients, projects and invoices in one place.': 'Почніть відстежувати клієнтів, проєкти та рахунки в одному місці.',
'Already have an account? Sign in': 'Уже маєте акаунт? Увійдіть',
'Have an invitation token?': 'Маєте токен запрошення?',
'Back to sign in': 'Повернутися до входу',
'Accept the invitation': 'Прийняти запрошення',
'Enter the invitation email, login, first name, last name, password and one-time token.': 'Введіть email із запрошення, логін, ім’я, прізвище, пароль та одноразовий токен.',
'Welcome to Mercurius': 'Ласкаво просимо до Mercurius',
'Sign in to access your workspace and manage your business.': 'Увійдіть, щоб отримати доступ до робочого простору та керувати своїм бізнесом.',
'Sign in': 'Увійти',
'Received in period': 'Отримано за період',
'From sent invoices': 'З виставлених рахунків',
'Outstanding': 'Заборгованість',
'No overdue invoices': 'Немає прострочених рахунків',
'Hours this week': 'Годин цього тижня',
'Out of 40 available hours': 'З 40 доступних годин',
'Effective rate': 'Ефективна ставка',
'Received ÷ worked hours': 'Отримано ÷ відпрацьовані години',
'Utilization': 'Завантаженість',
'Your work week': 'Ваш робочий тиждень',
'All proposals': 'Усі пропозиції',
"Focus on the work — we'll record the time.": 'Зосередьтеся на роботі — ми зафіксуємо час.',
'Member email': 'Email учасника',
'Project value': 'Вартість проєкту',
'BUDGET': 'БЮДЖЕТ',
'INVOICED': 'ВИСТАВЛЕНО РАХУНКІВ',
'EFFECTIVE RATE': 'ЕФЕКТИВНА СТАВКА',
'PAID': 'ОПЛАЧЕНО',
'of limit': 'з ліміту',
'LOGGED': 'ЗАФІКСОВАНО',
'PROJECT MARGIN': 'МАРЖА ПРОЄКТУ',
'Computed rate': 'Розрахункова ставка',
'Overview': 'Огляд',
'Milestones': 'Етапи',
'Recent activity': 'Остання активність',
'Monthly revenue': 'Місячний дохід',
'The total includes payments from all related projects.': 'Загальна сума включає платежі з усіх пов’язаних проєктів.',
'Revenue by client': 'Дохід за клієнтами',
'Client card': 'Картка клієнта',
'Debt': 'Заборгованість',
'Edit client': 'Редагувати клієнта',
'Project overview': 'Огляд проєкту',
'Incorrect login or password.': 'Неправильний логін або пароль.',
};

// ---------------------------------------------------------------------------
// Helpers used outside React – they read the module‑level currentLang.
// ---------------------------------------------------------------------------

export const getLang = (): Lang => currentLang;
export const getLocale = (): string => LOCALES[currentLang];

// ---------------------------------------------------------------------------
// React context
// ---------------------------------------------------------------------------

type I18nValue = {
  lang: Lang;
  setLang: (lang: Lang) => void;
  t: (key: string, vars?: Vars) => string;
  getLang: () => Lang;
  getLocale: () => string;
};

const LangContext = createContext<I18nValue | null>(null);

// ---------------------------------------------------------------------------
// LangProvider – stores the selected language in localStorage and syncs
// currentLang so that getLocale()/getLang() work anywhere.
// ---------------------------------------------------------------------------

export function LangProvider({ children }: { children: ReactNode }) {
  const [lang, setLangState] = useState<Lang>(() => currentLang);

  // Keep the module‑level store in sync immediately on change.
  const setLang = useCallback(
    (l: Lang) => {
      setLangState(l);
      setCurrentLang(l);
    },
    []
  );

  const t = useCallback(
    (key: string, vars?: Vars) => translate(lang, key, vars),
    [lang]
  );

  const value = useMemo(
    () => ({ lang, setLang, t, getLang: () => lang, getLocale: () => LOCALES[lang] }),
    [lang, setLang, t]
  );

  return <LangContext.Provider value={value}>{children}</LangContext.Provider>;
}

// ---------------------------------------------------------------------------
// Hook – throws if used outside LangProvider (fails fast) or returns English
// defaults when called outside (for legacy App.tsx compatibility).
// ---------------------------------------------------------------------------

export function useI18n(): I18nValue {
  const ctx = useContext(LangContext);
  if (ctx) return ctx;
  // Legacy fallback – English defaults, used when App.tsx calls useI18n before
  // the provider fully initialises (or when called outside provider).
  return {
    lang: 'en',
    setLang: () => {},
    t: (key: string) => (en as Record<string, string>)[key] ?? key,
    getLang: () => 'en' as Lang,
    getLocale: () => 'en-US',
  };
}

// ---------------------------------------------------------------------------
// Export the dictionaries – consumers can import { en, uk } if they need them.
// ---------------------------------------------------------------------------

export { en, uk };
