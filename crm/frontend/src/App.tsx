import { createContext, FormEvent, ReactNode, useContext, useEffect, useState } from 'react';
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate, useParams } from 'react-router-dom';
import {
  ArrowDownToLine, ArrowRight, BriefcaseBusiness, CalendarDays, Check, ChevronDown,
  ChevronLeft, ChevronRight, CircleDollarSign, Clock3, FileText, LayoutDashboard, ListFilter, Menu,
  MessageSquareText, MoreHorizontal, Moon, Paperclip, Pause, Pencil, Play, Plus, Search, Send, Settings2, Smile, Sun, Timer, Trash2,
  Users, X, LogOut,
} from 'lucide-react';
import { acceptInvitation, ApiError, apiRequest, authDisplayName, AuthUser, Client, configureTelegramBot, createProjectTelegramLink, downloadTelegramConversationMedia, Expense, ExpenseCategory, getProjectTelegramStatus, getTelegramBotStatus, Invoice, listTeamMembers, listTelegramConversationMessages, listTelegramConversations, loadWorkspace, Project, ProjectAssignment, ProjectMilestone, ProjectTelegramStatus, Proposal, ProposalStatus, ProjectStatus, ProjectType, removeProjectTelegramLink, removeTelegramBot, RetainerPeriod, sendTelegramConversationMedia, sendTelegramConversationMessage, setTelegramConversationLabel, deleteTelegramConversation, clearTelegramConversationHistory, SESSION_EXPIRED_EVENT, signIn, signUp, TelegramBotStatus, TelegramConversation, TelegramConversationMessage, TeamMember, WorkspaceData } from './api';
import { fetchNbuRate } from './nbu';
import { getLang, getLocale, LangProvider, useI18n } from './i18n'; 

const initialData: WorkspaceData = {
  clients: [
    { id: 'c1', name: 'TechNova', company: 'TechNova', email: 'hello@technova.io', color: 'violet' },
    { id: 'c2', name: 'Brightside Studio', company: 'Brightside Studio', email: 'team@brightside.studio', color: 'orange' },
    { id: 'c3', name: 'Dnipro Fintech', company: 'Dnipro Fintech', email: 'finance@dnipro.tech', color: 'blue' },
  ],
  proposals: [
    { id: 'q1', clientId: 'c1', projectId: '', name: 'Client portal redesign', status: 'Sent', total: 2400, deadline: '2026-12-30', items: [{ id: 'qi1', name: 'UX/UI design', quantity: 1, unitPrice: 900, amount: 900 }, { id: 'qi2', name: 'Frontend & integration', quantity: 1, unitPrice: 1500, amount: 1500 }] },
  ],
  expenses: [
    { id: 'ex1', projectId: 'p1', description: 'Cloud hosting', category: 'Software', amount: 24.99, currency: 'USD', spentOn: '2026-12-01' },
    { id: 'ex2', projectId: null, description: 'Design service subscription', category: 'Software', amount: 18, currency: 'USD', spentOn: '2026-12-03' },
  ],
  projects: [
    { id: 'p1', name: 'Analytics platform', clientId: 'c1', type: 'Hourly', status: 'In Progress', deadline: '2026-12-12', budget: 6400, hours: 62.5, limit: 80, rate: 85, color: 'violet' },
    { id: 'p2', name: 'Landing + CMS', clientId: 'c2', type: 'Fixed', status: 'In Review', deadline: '2026-12-08', budget: 4800, hours: 36, limit: 0, rate: 0, color: 'orange' },
    { id: 'p3', name: 'API support', clientId: 'c3', type: 'Retainer', status: 'In Progress', deadline: '2026-12-20', budget: 1200, hours: 12, limit: 20, rate: 0, color: 'blue' },
  ],
  entries: [
    { id: 't1', projectId: 'p1', note: 'Dashboard and interactive charts', date: '2026-12-01', hours: 3.5, status: 'Confirmed' },
    { id: 't2', projectId: 'p2', note: 'Responsive homepage version', date: '2026-11-30', hours: 2, status: 'Confirmed' },
    { id: 't3', projectId: 'p1', note: 'API integration prep', date: '2026-11-28', hours: 5, status: 'Billed' },
  ],
  invoices: [
    { id: 'i1', number: 'INV-2026-014', projectId: 'p2', amount: 1440, status: 'Sent', issued: '2026-11-28', due: '2026-12-12', paid: 0 },
    { id: 'i2', number: 'INV-2026-013', projectId: 'p3', amount: 1200, status: 'Sent', issued: '2026-11-20', due: '2026-11-20', paid: 0 },
    { id: 'i3', number: 'INV-2026-012', projectId: 'p1', amount: 1350, status: 'Paid', issued: '2026-11-15', due: '2026-11-30', paid: 1350 },
  ],
  payments: [{ id: 'pay1', invoiceId: 'i3', amount: 1350, paidOn: '2026-11-27' }],
  messages: [
    { id: 'm1', projectId: 'p1', author: 'Roman', message: 'Updated the interactive report — you can view it in staging.', time: '10:24' },
    { id: 'm2', projectId: 'p1', author: 'Maria · TechNova', message: 'Great, we will review it today. Thanks!', time: '10:41' },
    { id: 'm3', projectId: 'p2', author: 'Roman', message: 'Homepage layout is ready for review.', time: 'Yesterday' },
  ],
  team: [{ id: 'demo-owner', email: 'roman@example.com', login: 'roman', displayName: 'Roman', role: 'Owner' }],
  projectAssignments: [],
  milestones: [],
  retainerPeriods: [],
  activities: [],
  timer: null,
};

type WorkspaceContextValue = {
  data: WorkspaceData;
  setData: React.Dispatch<React.SetStateAction<WorkspaceData>>;
  user: AuthUser | null;
  apiMode: boolean;
  apiError: string;
  clearApiError: () => void;
  runApi: (operation: () => Promise<void>) => void;
  refresh: () => Promise<void>;
  logout: () => void;
  money: (amount: number) => string;
  currency: string;
  setCurrency: (c: string) => void;
};
const DataContext = createContext<WorkspaceContextValue | null>(null);
function useWorkspace() {
  const context = useContext(DataContext);
  if (!context) throw new Error('Workspace context is missing');
  return context;
}
const savedAuth = (): AuthUser | null => {
  try {
    const saved = localStorage.getItem('mercurius-auth');
    if (!saved) return null;
    const parsed: unknown = JSON.parse(saved);
    if (!parsed || typeof parsed !== 'object') return null;
    const user = parsed as Partial<AuthUser>;
    const login = typeof user.login === 'string' ? user.login : user.email;
    if (typeof user.accessToken !== 'string' || typeof user.userId !== 'string' ||
      typeof login !== 'string' || typeof user.role !== 'string') return null;
    return {
      accessToken: user.accessToken,
      userId: user.userId,
      login,
      firstName: typeof user.firstName === 'string' ? user.firstName : '',
      lastName: typeof user.lastName === 'string' ? user.lastName : '',
      email: typeof user.email === 'string' ? user.email : null,
      role: user.role as AuthUser['role'],
    };
  } catch (error) {
    console.error('Could not restore CRM session', error);
    return null;
  }
};
const migrateSavedData = (raw: Record<string, unknown>): Record<string, unknown> => {
  const projectStatus: Record<string, string> = { 'Обговорення': 'Discussion', 'В роботі': 'In Progress', 'На перевірці': 'In Review', 'Завершено': 'Completed', 'Оплачено': 'Paid' };
  const projectType: Record<string, string> = { 'Погодинна': 'Hourly', 'Фікс': 'Fixed', 'Ретейнер': 'Retainer' };
  const generic: Record<string, string> = { 'Чернетка': 'Draft', 'Надіслано': 'Sent', 'Частково': 'Partial', 'Оплачено': 'Paid', 'Прийнято': 'Accepted', 'Відхилено': 'Declined', 'Перетворено': 'Converted', 'Заплановано': 'Planned', 'Виконано': 'Completed', 'Рахунок створено': 'Invoiced', 'Підтверджено': 'Confirmed', 'Виставлено': 'Billed' };
  const mapStatus = (value: unknown, table: Record<string, string>) => typeof value === 'string' ? (table[value] ?? value) : value;
  const result: Record<string, unknown> = { ...raw };
  if (Array.isArray(raw.projects)) result.projects = (raw.projects as Record<string, unknown>[]).map(project => ({ ...project, status: mapStatus(project.status, projectStatus), type: mapStatus(project.type, projectType) }));
  if (Array.isArray(raw.proposals)) result.proposals = (raw.proposals as Record<string, unknown>[]).map(proposal => ({ ...proposal, status: mapStatus(proposal.status, generic) }));
  if (Array.isArray(raw.invoices)) result.invoices = (raw.invoices as Record<string, unknown>[]).map(invoice => ({ ...invoice, status: mapStatus(invoice.status, generic) }));
  if (Array.isArray(raw.entries)) result.entries = (raw.entries as Record<string, unknown>[]).map(entry => ({ ...entry, status: mapStatus(entry.status, generic) }));
  if (Array.isArray(raw.milestones)) result.milestones = (raw.milestones as Record<string, unknown>[]).map(milestone => ({ ...milestone, status: mapStatus(milestone.status, generic) }));
  if (Array.isArray(raw.retainerPeriods)) result.retainerPeriods = (raw.retainerPeriods as Record<string, unknown>[]).map(period => ({ ...period, status: mapStatus(period.status, generic) }));
  return result;
};
const loadDemoData = (): WorkspaceData => {
  try {
    const saved = localStorage.getItem('mercurius-crm');
    return saved ? { ...initialData, ...migrateSavedData(JSON.parse(saved) as Record<string, unknown>) } : initialData;
  } catch (error) {
    console.error('Could not load saved CRM data', error);
    return initialData;
  }
};
const navItems = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/clients', label: 'Clients', icon: Users },
  { to: '/projects', label: 'Projects', icon: BriefcaseBusiness },
  { to: '/proposals', label: 'Proposals', icon: FileText },
  { to: '/time', label: 'Time', icon: Timer },
  { to: '/finance', label: 'Finance', icon: CircleDollarSign },
  { to: '/team', label: 'Team', icon: Settings2 },
  { to: '/chats', label: 'Chats', icon: MessageSquareText },
];
const statuses: ProjectStatus[] = ['Discussion', 'In Progress', 'In Review', 'Completed', 'Paid'];
const periods = ['Week', 'Month', 'Quarter'];
const expenseCategories: { value: ExpenseCategory; label: string }[] = [
  { value: 'Software', label: 'Software & services' },
  { value: 'Equipment', label: 'Equipment' },
  { value: 'Travel', label: 'Travel' },
  { value: 'Fees', label: 'Fees' },
  { value: 'Taxes', label: 'Taxes' },
  { value: 'Other', label: 'Other' },
];
const expenseCategoryText = (category: ExpenseCategory) => expenseCategories.find(item => item.value === category)?.label ?? category;
const MONTH_LETTERS: Record<string, string[]> = {
  uk: ['С', 'Л', 'Б', 'К', 'Т', 'Ч', 'Л', 'С', 'В', 'Ж', 'Л', 'Г'],
  en: ['J', 'F', 'M', 'A', 'M', 'J', 'J', 'A', 'S', 'O', 'N', 'D'],
};
const createMoneyFormatter = (currency: string, rates: Record<string, number>) => (amount: number) => {
  const rate = (rates[currency] ?? 1) / (rates['USD'] ?? 1);
  const converted = amount * rate;
  return new Intl.NumberFormat(getLocale(), { style: 'currency', currency, maximumFractionDigits: 2 }).format(converted);
};
const money = createMoneyFormatter('USD', { USD: 1, UAH: 41, EUR: 0.92 });
const hoursText = (hours: number) => `${hours.toLocaleString(getLocale(), { maximumFractionDigits: 1 })} ${getLang() === 'uk' ? 'год' : 'h'}`;
const dateText = (value: string) => value ? new Intl.DateTimeFormat(getLocale(), { day: '2-digit', month: '2-digit' }).format(new Date(`${value}T12:00:00`)) : '—';
const today = () => new Date().toISOString().slice(0, 10);
const id = () => crypto.randomUUID();
const clientName = (clients: Client[], clientId: string) => clients.find(client => client.id === clientId)?.name ?? 'No client';

export default function App() {
  const navigate = useNavigate();
  const [data, setData] = useState<WorkspaceData>(loadDemoData);
  const [user, setUser] = useState<AuthUser | null>(savedAuth);
  const [showDemo, setShowDemo] = useState(false);
  const [loading, setLoading] = useState(Boolean(savedAuth()));
  const [apiError, setApiError] = useState('');
  const [loadError, setLoadError] = useState('');
  const [sessionNotice, setSessionNotice] = useState('');
  const [currency, setCurrencyState] = useState<string>(() => {
    if (typeof localStorage === 'undefined') return 'USD';
    const saved = localStorage.getItem('mercurius-currency');
    return saved === 'USD' || saved === 'UAH' || saved === 'EUR' ? saved : 'USD';
  });
  const [rates, setRates] = useState<Record<string, number>>({ USD: 1, UAH: 41, EUR: 0.92 });
  useEffect(() => {
    if (typeof localStorage !== 'undefined') localStorage.setItem('mercurius-currency', currency);
  }, [currency]);
  useEffect(() => {
    let active = true;
    Promise.all([fetchNbuRate('USD'), fetchNbuRate('EUR')])
      .then(([usdRate, eurRate]) => {
        if (active && usdRate > 0 && eurRate > 0) {
          setRates({ USD: 1, UAH: usdRate, EUR: usdRate / eurRate });
        }
      })
      .catch(() => {});
    return () => { active = false; };
  }, []);
  const setCurrency = (c: string) => setCurrencyState(c);
  const moneyFn = createMoneyFormatter(currency, rates);
  useEffect(() => {
    if (user) return;
    try { localStorage.setItem('mercurius-crm', JSON.stringify(data)); }
    catch (error) { console.error('Could not save CRM data', error); }
  }, [data, user]);
  useEffect(() => {
    const handleSessionExpired = () => {
      localStorage.removeItem('mercurius-auth');
      setUser(null);
      setShowDemo(false);
      setLoading(false);
      setLoadError('');
      setApiError('');
      setSessionNotice('Ваша сесія істекла або stala недіійною. Будь ласка, увійдіть знову.');
    };
    window.addEventListener(SESSION_EXPIRED_EVENT, handleSessionExpired);
    return () => window.removeEventListener(SESSION_EXPIRED_EVENT, handleSessionExpired);
  }, []);
  useEffect(() => {
    if (!user) {
      setLoading(false);
      return;
    }
    let active = true;
    setLoading(true);
    setLoadError('');
    loadWorkspace(user).then(workspace => {
      if (active) setData(workspace);
    }).catch(error => {
      if (active) setLoadError(error instanceof Error ? error.message : 'Failed to load the workspace.');
    }).finally(() => {
      if (active) setLoading(false);
    });
    return () => { active = false; };
  }, [user?.accessToken]);
  const refresh = async () => {
    if (!user) return;
    setData(await loadWorkspace(user));
  };
  const runApi = (operation: () => Promise<void>) => {
    setApiError('');
    void operation().catch(error => setApiError(error instanceof Error ? error.message : ('THE ACTION COULD NOT BE COMPLETED.')));
  };
  const logout = () => {
    localStorage.removeItem('mercurius-auth');
    setUser(null);
    setData(loadDemoData());
    setShowDemo(false);
    setApiError('');
    setLoadError('');
    setLoading(false);
    setSessionNotice('');
  };
  const authenticate = async (credentials: { login: string; firstName: string; lastName: string; password: string; workspaceName: string; email: string; invitationToken: string }, mode: 'login' | 'register' | 'invite') => {
    setApiError('');
    setSessionNotice('');
    try {
      setLoading(true);
      const session = mode === 'invite'
        ? await acceptInvitation(credentials.email, credentials.login, credentials.firstName, credentials.lastName, credentials.password, credentials.invitationToken)
        : mode === 'register'
          ? await signUp(credentials.login, credentials.firstName, credentials.lastName, credentials.password, credentials.workspaceName)
          : await signIn(credentials.login, credentials.password);
      localStorage.setItem('mercurius-auth', JSON.stringify(session));
      setUser(session);
      setShowDemo(false);
      navigate(session.role === 'Executor' ? '/projects' : '/', { replace: true });
    } catch (error) {
      setApiError(error instanceof Error ? error.message : ('SIGN IN FAILED'));
      setLoading(false);
    }
  };
  const value: WorkspaceContextValue = { data, setData, user, apiMode: !!user, apiError, clearApiError: () => setApiError(''), runApi, refresh, logout, money: moneyFn, currency, setCurrency };
  const content = !user && !showDemo
    ? <AuthScreen error={apiError} notice={sessionNotice} onSubmit={authenticate} onDemo={() => setShowDemo(true)} />
    : loading
      ? <div className="app-loading">Loading workspace…</div>
      : user && loadError
        ? <WorkspaceLoadError error={loadError} logout={logout} />
        : <DataContext.Provider value={value}><Routes><Route element={<Shell />}>
    <Route index element={user?.role === 'Executor' ? <ExecutorHome /> : <Dashboard />} />
    <Route path="clients" element={user?.role === 'Executor' ? <RestrictedPage /> : <Clients />} />
    <Route path="projects" element={<Projects />} /><Route path="projects/:projectId" element={<ProjectDetail />} />
    <Route path="proposals" element={user?.role === 'Executor' ? <RestrictedPage /> : <Proposals />} />
    <Route path="time" element={<TimePage />} /><Route path="finance" element={user?.role === 'Executor' ? <RestrictedPage /> : <Finance />} />
    <Route path="team" element={user?.role === 'Executor' ? <RestrictedPage /> : <Team />} />
    <Route path="chats" element={<Chats />} /><Route path="*" element={<Dashboard />} />
  </Route></Routes></DataContext.Provider>;
  return <LangProvider>{content}</LangProvider>;
}

function ThemeToggle() {
  const { t } = useI18n();
  const [theme, setTheme] = useState<'light' | 'dark'>(() => document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light');
  useEffect(() => {
    const updateTheme = () => setTheme(document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light');
    const observer = new MutationObserver(() => updateTheme());
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    updateTheme();
    return () => observer.disconnect();
  }, []);
  const toggle = () => {
    const next = theme === 'dark' ? 'light' : 'dark';
    document.documentElement.dataset.theme = next;
    localStorage.setItem('mercurius-theme', next);
    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) meta.setAttribute('content', next === 'dark' ? '#101613' : '#f7f7f4');
    setTheme(next);
  };
  const isDark = theme === 'dark';
  return <button className="icon-btn theme-toggle" type="button" onClick={toggle} aria-label={t(isDark ? 'Switch to light theme' : 'Switch to dark theme')} title={t(isDark ? 'Light theme' : 'Dark theme')}>{isDark ? <Sun size={18} /> : <Moon size={18} />}</button>;
}
function LanguageToggle() {
  const { lang, setLang, t } = useI18n();
  const next: 'uk' | 'en' = lang === 'en' ? 'uk' : 'en';
  return <button className="icon-btn theme-toggle lang-toggle" type="button" onClick={() => setLang(next)} aria-label={t('Switch language')} title={next === 'uk' ? 'Українська' : 'English'}>{next === 'uk' ? 'UA' : 'EN'}</button>;
}
function Shell() {
  const { data, user, apiMode, apiError, clearApiError, logout, currency, setCurrency } = useWorkspace();
  const { t } = useI18n();
  const [menuOpen, setMenuOpen] = useState(false);
  const [theme, setTheme] = useState<'light' | 'dark'>('light');
  const location = useLocation();
  const navigate = useNavigate();
  const visibleNav = navItems.filter(item => user?.role !== 'Executor' || !['/', '/clients', '/finance', '/team'].includes(item.to));
  const title = navItems.find(item => item.to === location.pathname)?.label ?? (location.pathname.startsWith('/projects/') ? 'Project detail' : 'Dashboard');
  const timerProject = data.projects.find(project => project.id === data.timer?.projectId);
  const userName = user ? authDisplayName(user) : 'Roman';
  useEffect(() => {
    const updateTheme = () => setTheme(document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light');
    const observer = new MutationObserver(() => updateTheme());
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    updateTheme();
    return () => observer.disconnect();
  }, []);
  return <div className="app-shell">
    <aside className={`sidebar ${menuOpen ? 'sidebar-open' : ''}`}>
      <NavLink className="brand" to="/" onClick={() => setMenuOpen(false)} aria-label="Mercurius CRM"><img src={theme === 'dark' ? "/assets/logomercuriuscrm-night.png" : "/assets/logomercuriuscrm.png"} alt="Mercurius CRM" className="logo-black" /></NavLink>
      <div className="nav-caption">{t('WORKSPACE')}</div>
      <nav className="side-nav" aria-label={t('Main menu')}>{visibleNav.map(({ to, label, icon: Icon }) => <NavLink key={to} to={to} end={to === '/'} onClick={() => setMenuOpen(false)} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}><Icon size={18} strokeWidth={1.8} /><span>{t(label)}</span>{label === 'Finance' && data.invoices.some(invoice => invoice.status === 'Sent') && <i className="nav-dot" />}</NavLink>)}</nav>
      <div className="sidebar-bottom">
        {!apiMode && <div className="demo-label">{t('DEMO DATA · STORED IN YOUR BROWSER')}</div>}
        <div className="profile">
          <div className="avatar">{userName.slice(0, 1).toUpperCase()}</div>
          <div><b>{userName}</b><small>{t(user?.role ?? 'Owner')}</small></div>
          {apiMode && <button className="profile-menu-button" aria-label={t('Sign out of account')} onClick={logout}><LogOut size={18} /></button>}
        </div>
      </div>
    </aside>
    {menuOpen && <button className="mobile-backdrop" aria-label={t('Close menu')} onClick={() => setMenuOpen(false)} />}
    <main className="main-area"><header className="topbar"><button className="icon-btn menu-toggle" aria-label={t('Open menu')} onClick={() => setMenuOpen(true)}><Menu size={20} /></button><div className="breadcrumbs">{t('Workspace')} <ChevronRight size={14} /> <b>{t(title)}</b></div><div className="top-actions"><label className="currency-select" title={t('Display currency')}><CircleDollarSign size={14} /><select value={currency} onChange={event => setCurrency(event.target.value)}><option value="USD">USD</option><option value="UAH">UAH</option><option value="EUR">EUR</option></select></label><LanguageToggle /><ThemeToggle />{data.timer && timerProject && <button className="timer-pill" onClick={() => navigate('/time')}><span className="live-dot" />{timerProject.name}<span className="timer-pill-time"><TimerClock startedAt={data.timer.startedAt} /></span></button>}</div></header>
      <div className="page-wrap">{apiError && <div className="api-error" role="alert">{apiError}<button onClick={clearApiError} aria-label={t('Dismiss message')}>×</button></div>}<Outlet /></div><footer className="footer"><span>Mercurius CRM</span><span>{t('Made for independent work')} <span className="footer-heart">♥</span></span></footer>
    </main>
  </div>;
}

function AuthScreen({ error, notice, onSubmit, onDemo }: { error: string; notice: string; onSubmit: (credentials: { login: string; firstName: string; lastName: string; password: string; workspaceName: string; email: string; invitationToken: string }, mode: 'login' | 'register' | 'invite') => Promise<void>; onDemo: () => void }) {
  const { t } = useI18n();
  const [mode, setMode] = useState<'login' | 'register' | 'invite'>('login');
  const register = mode === 'register';
  const acceptingInvite = mode === 'invite';
  const [busy, setBusy] = useState(false);
  const [theme, setTheme] = useState<'light' | 'dark'>(() => document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light');
  useEffect(() => {
    const updateTheme = () => setTheme(document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light');
    const observer = new MutationObserver(updateTheme);
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    updateTheme();
    return () => observer.disconnect();
  }, []);
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    setBusy(true);
    try {
      await onSubmit({
        login: String(form.get('login')),
        firstName: String(form.get('firstName') ?? ''),
        lastName: String(form.get('lastName') ?? ''),
        password: String(form.get('password')),
        workspaceName: String(form.get('workspaceName') ?? ''),
        email: String(form.get('email') ?? ''),
        invitationToken: String(form.get('invitationToken') ?? ''),
      }, mode);
    } finally {
      setBusy(false);
    }
  };
  return <main className="auth-page"><section className="auth-card">
    <div className="auth-toggles"><ThemeToggle /><LanguageToggle /></div>
    <div className="auth-brand"><img src={theme === 'dark' ? "/assets/logomercuriuscrm-night.png" : "/assets/logomercuriuscrm.png"} alt="Mercurius CRM" className="logo-black" /></div>
    <h1>{t(register ? 'Create your workspace' : acceptingInvite ? 'Accept the invitation' : 'Welcome to Mercurius')}</h1>
    <p>{t(register ? 'Start tracking clients, projects and invoices in one place.' : acceptingInvite ? 'Enter the invitation email, login, first name, last name, password and one-time token.' : 'Sign in to access your workspace and manage your business.')}</p>
    {error && <div className="api-error" role="alert">{t(error)}</div>}
    {notice && <div className="api-error notice" role="status">{t(notice)}</div>}
    <form className="auth-form" onSubmit={submit}>
      <label>{t('Login')}<input name="login" autoComplete="username" required /></label>
      {(register || acceptingInvite) && <>
        <label>{t('First name')}<input name="firstName" autoComplete="given-name" maxLength={100} required /></label>
        <label>{t('Last name')}<input name="lastName" autoComplete="family-name" maxLength={100} required /></label>
      </>}
      {acceptingInvite && <label>{t('Invitation email')}<input name="email" type="email" autoComplete="email" required /></label>}
      <label>{t('Password')}<input name="password" type="password" autoComplete={register || acceptingInvite ? 'new-password' : 'current-password'} minLength={register || acceptingInvite ? 12 : undefined} required /></label>
      {register && <label>{t('Workspace name')}<input name="workspaceName" autoComplete="organization" required /></label>}
      {acceptingInvite && <label>{t('Invitation token')}<input name="invitationToken" autoComplete="one-time-code" required /></label>}
      <Button type="submit">{t(busy ? 'Please wait…' : register ? 'Create account' : acceptingInvite ? 'Accept invitation' : 'Sign in')}</Button>
    </form>
    <button className="auth-switch" onClick={() => setMode(register ? 'login' : 'register')}>{t(register ? 'Already have an account? Sign in' : 'Create account')}</button>
    <button className="auth-switch" onClick={() => setMode(acceptingInvite ? 'login' : 'invite')}>{t(acceptingInvite ? 'Back to sign in' : 'Have an invitation token?')}</button>
    <button className="auth-demo" onClick={onDemo}>{t('Continue in demo mode')}</button>
  </section></main>;
}

function WorkspaceLoadError({ error, logout }: { error: string; logout: () => void }) {
  const { t } = useI18n();
  return <main className="auth-page"><section className="auth-card">
    <ThemeToggle />
    <h1>{t('Failed to load the workspace')}</h1>
    <p className="load-error-text">{t(error)}</p>
    <div className="auth-actions"><Button onClick={() => window.location.reload()}>{t('Try again')}</Button><Button variant="secondary" onClick={logout}>{t('Sign out')}</Button></div>
  </section></main>;
}

function ExecutorHome() {
  const { data } = useWorkspace();
  return <div className="page-content"><PageTitle eyebrow={('YOUR WORKSPACE')} title={('Assigned projects')} description={('Projects you have been added to are shown here.')} /><div className="stat-grid"><StatCard label="Projects" value={String(data.projects.length)} note="Available to you" icon={BriefcaseBusiness} link="/projects" /><StatCard label="My hours" value={hoursText(data.entries.reduce((sum, entry) => sum + entry.hours, 0))} note="Logged time" icon={Clock3} link="/time" /><StatCard label="Chats" value={String(data.projects.length)} note="For assigned projects" icon={MessageSquareText} link="/chats" /></div><Projects /></div>;
}

function RestrictedPage() {
  return <div className="page-content"><PageTitle title={('NOT ENOUGH PERMISSIONS')} description={('This section is available only to workspace owners and managers.')} /></div>;
}

function PageTitle({ eyebrow, title, description, actions }: { eyebrow?: string; title: string; description?: string; actions?: ReactNode }) {
  const { t } = useI18n();
  return <div className="page-title"><div>{eyebrow && <div className="eyebrow">{t(eyebrow)}</div>}<h1>{t(title)}</h1>{description && <p>{t(description)}</p>}</div>{actions && <div className="page-actions">{actions}</div>}</div>;
}
function Button({ children, variant = 'primary', onClick, icon: Icon, type = 'button', disabled }: { children: ReactNode; variant?: 'primary' | 'secondary' | 'quiet' | 'danger'; onClick?: () => void; icon?: typeof Plus; type?: 'button' | 'submit'; disabled?: boolean }) {
  return <button type={type} className={`button button-${variant}`} onClick={onClick} disabled={disabled}>{Icon && <Icon size={16} />}{children}</button>;
}
function Card({ children, className = '' }: { children: ReactNode; className?: string }) { return <section className={`card ${className}`}>{children}</section>; }
function SectionHeading({ title, action }: { title: string; action?: ReactNode }) { const { t } = useI18n(); return <div className="section-heading"><h2>{t(title)}</h2>{action}</div>; }
function StatusBadge({ children }: { children: string }) { const { t } = useI18n(); return <span className={`status-badge status-${children.replaceAll(' ', '-').toLowerCase()}`}><i />{t(children)}</span>; }
function Avatar({ name, color = 'violet', small = false }: { name: string; color?: string; small?: boolean }) { return <span className={`client-avatar ${color} ${small ? 'client-avatar-small' : ''}`}>{name.slice(0, 1)}</span>; }
function TimerClock({ startedAt }: { startedAt: string }) {
  const [, refresh] = useState(0);
  useEffect(() => { const timer = window.setInterval(() => refresh(value => value + 1), 1000); return () => clearInterval(timer); }, []);
  const seconds = Math.max(0, Math.floor((Date.now() - new Date(startedAt).getTime()) / 1000));
  return <>{String(Math.floor(seconds / 3600)).padStart(2, '0')}:{String(Math.floor(seconds / 60) % 60).padStart(2, '0')}:{String(seconds % 60).padStart(2, '0')}</>;
}
function StatCard({ label, value, note, icon: Icon, tone = 'default', link }: { label: string; value: string; note: string; icon: typeof Plus; tone?: string; link?: string }) {
  const { t } = useI18n();
  const content = <><div className="stat-top"><span>{t(label)}</span><span className={`stat-icon ${tone}`}><Icon size={17} /></span></div><strong>{value}</strong><small>{t(note)}</small></>;
  return link ? <NavLink className="card stat-card" to={link}>{content}</NavLink> : <div className="card stat-card">{content}</div>;
}

function Dashboard() {
  const { data, money } = useWorkspace();
  const { t } = useI18n();
  const navigate = useNavigate();
  const [period, setPeriod] = useState('Month');
  const periodStart = new Date();
  if (period === 'Week') periodStart.setDate(periodStart.getDate() - 7);
  else if (period === 'Month') periodStart.setDate(periodStart.getDate() - 30);
  else if (period === 'Quarter') periodStart.setDate(periodStart.getDate() - 90);
  else periodStart.setMonth(0, 1);
  periodStart.setHours(0, 0, 0, 0);
  const received = data.payments.filter(payment => new Date(`${payment.paidOn}T00:00:00`) >= periodStart).reduce((sum, payment) => sum + payment.amount, 0);
  const due = data.invoices.filter(invoice => ['Sent', 'Partial'].includes(invoice.status)).reduce((sum, invoice) => sum + invoice.amount - invoice.paid, 0);
  const overdue = data.invoices.filter(invoice => ['Sent', 'Partial'].includes(invoice.status) && invoice.due < today()).reduce((sum, invoice) => sum + invoice.amount - invoice.paid, 0);
  const weekStart = new Date();
  weekStart.setDate(weekStart.getDate() - 7);
  const weekHours = data.entries.filter(entry => new Date(`${entry.date}T12:00:00`) >= weekStart).reduce((sum, entry) => sum + entry.hours, 0);
  const periodHours = data.entries.filter(entry => new Date(`${entry.date}T12:00:00`) >= periodStart).reduce((sum, entry) => sum + entry.hours, 0);
  const upcoming = [...data.projects].filter(project => project.status !== 'Paid' && project.deadline >= today()).sort((a, b) => a.deadline.localeCompare(b.deadline)).slice(0, 3);
  const outstanding = data.invoices.filter(invoice => ['Sent', 'Partial'].includes(invoice.status)).slice(0, 3);
  const activeProjects = data.projects.filter(project => !['Completed', 'Paid'].includes(project.status)).length;
const dashboardDate = new Intl.DateTimeFormat(getLocale(), { weekday: 'long', day: 'numeric', month: 'long' }).format(new Date()).toLocaleUpperCase(getLocale());
  const now = new Date();
  const getChartData = () => {
    if (period === 'Week') {
      const labels = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];
      const weekStart = new Date(now);
      const dayOfWeek = weekStart.getDay();
      weekStart.setDate(weekStart.getDate() - (dayOfWeek === 0 ? 6 : dayOfWeek - 1));
      weekStart.setHours(0, 0, 0, 0);
      const values = labels.map((_, i) => {
        const d = new Date(weekStart);
        d.setDate(d.getDate() + i);
        const dateStr = d.toISOString().slice(0, 10);
        return data.payments.filter(p => p.paidOn === dateStr).reduce((s, p) => s + p.amount, 0);
      });
      const highlightIndex = (dayOfWeek === 0 ? 6 : dayOfWeek - 1);
      return { labels, values, highlightIndex };
    }
    if (period === 'Month') {
      const daysInMonth = new Date(now.getFullYear(), now.getMonth() + 1, 0).getDate();
      const labels = Array.from({ length: daysInMonth }, (_, i) => String(i + 1));
      const values = labels.map((_, i) => {
        const d = new Date(now.getFullYear(), now.getMonth(), i + 1);
        const dateStr = d.toISOString().slice(0, 10);
        return data.payments.filter(p => p.paidOn === dateStr).reduce((s, p) => s + p.amount, 0);
      });
      return { labels, values, highlightIndex: now.getDate() - 1 };
    }
    // Quarter
    const quarter = Math.floor(now.getMonth() / 3);
    const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
    const labels = months.slice(quarter * 3, quarter * 3 + 3);
    const values = labels.map((_, i) => {
      const m = quarter * 3 + i;
      return data.payments.filter(p => {
        const d = new Date(`${p.paidOn}T00:00:00`);
        return d.getFullYear() === now.getFullYear() && d.getMonth() === m;
      }).reduce((s, p) => s + p.amount, 0);
    });
    return { labels, values, highlightIndex: now.getMonth() % 3 };
  };
  const chartData = getChartData();
  const chartMax = Math.max(1, ...chartData.values);
  return <div className="page-content">
    <PageTitle eyebrow={dashboardDate} title="Dashboard" description="Your work week — short and to the point." actions={<><Button variant="secondary" icon={Plus} onClick={() => navigate('/time')}>{t('Log time')}</Button><Button variant="secondary" icon={Plus} onClick={() => navigate('/projects')}>{t('New project')}</Button><Button icon={Plus} onClick={() => navigate('/finance')}>{t('New invoice')}</Button></>} />
    <div className="period-row"><div className="segmented">{periods.map(value => <button key={value} className={period === value ? 'selected' : ''} onClick={() => setPeriod(value)}>{t(value)}</button>)}</div><span className="muted small-text">{t('Metrics for {period}', { period: t(period) })}</span></div>
    <div className="stat-grid">
      <StatCard label="Revenue" value={money(received)} note="Received in period" icon={CircleDollarSign} tone="green" link="/finance" />
      <StatCard label="Outstanding" value={money(due)} note="From sent invoices" icon={ArrowDownToLine} tone="blue" link="/finance" />
      <StatCard label="Overdue debt" value={money(overdue)} note={overdue ? 'Needs your attention' : 'No overdue invoices'} icon={CalendarDays} tone="red" link="/finance" />
      <StatCard label="Hours this week" value={`${weekHours.toLocaleString(getLocale())} / 40`} note="Out of 40 available hours" icon={Clock3} tone="amber" link="/time" />
      <StatCard label="Effective rate" value={`${money(periodHours ? Math.round(received / periodHours) : 0)}${getLang() === 'uk' ? '/год' : '/h'}`} note="Received ÷ worked hours" icon={CircleDollarSign} tone="purple" link="/finance" />
      <StatCard label="Utilization" value={`${Math.min(100, Math.round(weekHours / 40 * 100))}%`} note="Your work week" icon={BriefcaseBusiness} tone="teal" link="/time" />
    </div>
    <div className="dashboard-grid">
      <Card className="revenue-card"><SectionHeading title="Revenue trend" action={<button className="select-like">{t(period)}<ChevronDown size={14} /></button>} /><div className="revenue-total">{money(received)} <span className="trend">{t('for selected period')}</span></div><div className="chart-area"><div className="chart-y"><span>{money(chartMax)}</span><span>{money(chartMax * .66)}</span><span>{money(chartMax * .33)}</span><span>$0</span></div><div className="bar-chart">{chartData.values.map((amount, index) => <div className="chart-col" key={index}><div className={`chart-bar ${index === chartData.highlightIndex ? 'highlight' : ''}`} style={{ height: `${Math.max(3, amount / chartMax * 100)}%` }} /><small>{chartData.labels[index]}</small></div>)}</div></div></Card>
      <Card className="focus-card"><SectionHeading title="This week" /><div className="focus-highlight"><div className="focus-icon"><Timer size={18} /></div><div><b>{t(data.timer ? 'Timer running' : 'Time for focused work')}</b><small>{data.timer ? t('Time is tracked automatically') : t('{n} active projects need your attention', { n: activeProjects })}</small></div><button className="round-arrow" onClick={() => navigate('/time')}><ArrowRight size={17} /></button></div><div className="focus-progress"><div><span>{t('Weekly plan')}</span><b>{weekHours.toLocaleString(getLocale())}<small>{getLang() === 'uk' ? ' / 40 год' : ' / 40 h'}</small></b></div><div className="progress"><i style={{ width: `${Math.min(100, weekHours / 40 * 100)}%` }} /></div><small>{t('{n} hours left to reach your goal', { n: Math.max(0, Math.round(40 - weekHours)) })}</small></div><div className="focus-footer"><span><span className="live-dot" /> {t('{n} active projects', { n: activeProjects })}</span><button className="text-button" onClick={() => navigate('/projects')}>{t('View')} <ArrowRight size={14} /></button></div></Card>
      <Card className="wide-card"><SectionHeading title="Upcoming deadlines" action={<NavLink className="text-button" to="/projects">{t('All projects')} <ArrowRight size={14} /></NavLink>} /><div className="deadline-list">{upcoming.map(project => <button className="deadline-row" key={project.id} onClick={() => navigate(`/projects/${project.id}`)}><Avatar name={clientName(data.clients, project.clientId)} color={project.color} /><div className="deadline-name"><b>{project.name}</b><small>{clientName(data.clients, project.clientId)} · {t(project.type)}</small></div><span className="deadline-date">{dateText(project.deadline)}</span><div className="mini-progress"><i style={{ width: `${Math.min(100, project.hours / (project.limit || 40) * 100)}%` }} /></div><ArrowRight size={15} className="muted-icon" /></button>)}</div></Card>
      <Card className="wide-card invoice-widget"><SectionHeading title="Awaiting payment" action={<NavLink className="text-button" to="/finance">{t('All invoices')} <ArrowRight size={14} /></NavLink>} /><div className="invoice-list">{outstanding.map(invoice => { const project = data.projects.find(item => item.id === invoice.projectId); const overdueInvoice = invoice.due < today(); return <div className="invoice-row" key={invoice.id}><div className="invoice-number"><span className="invoice-icon"><CircleDollarSign size={17} /></span><div><b>{invoice.number}</b><small>{project?.name} · {project ? clientName(data.clients, project.clientId) : ''}</small></div></div><span className="invoice-due">{t('Due {date}', { date: dateText(invoice.due) })}</span><b>{money(invoice.amount - invoice.paid)}</b><StatusBadge>{overdueInvoice ? 'Overdue' : invoice.status}</StatusBadge></div>; })}</div></Card>
      
    </div>
  </div>;
}
function Activity({ icon, title, text, tone }: { icon: ReactNode; title: string; text: string; tone: string }) { return <div className="activity-item"><span className={`activity-icon ${tone}`}>{icon}</span><div><b>{title}</b><small>{text}</small></div></div>; }

function Projects() {
  const { data, setData, apiMode, user, runApi, refresh } = useWorkspace();
  const { t } = useI18n();
  const canManage = !apiMode || user?.role !== 'Executor';
  const navigate = useNavigate();
  const [mode, setMode] = useState<'Kanban' | 'List'>('Kanban');
  const [query, setQuery] = useState('');
  const [typeFilter, setTypeFilter] = useState('All types');
  const [showForm, setShowForm] = useState(false);
  const filtered = data.projects.filter(project => (`${project.name} ${clientName(data.clients, project.clientId)}`).toLowerCase().includes(query.toLowerCase()) && (typeFilter === 'All types' || project.type === typeFilter));
  const changeStatus = (projectId: string, status: ProjectStatus) => {
    if (apiMode && user) {
      const apiStatus = ({ 'Discussion': 'Discussion', 'In Progress': 'InProgress', 'In Review': 'InReview', 'Completed': 'Completed', 'Paid': 'Paid' } as const)[status];
      runApi(async () => { await apiRequest(user, `/api/projects/${projectId}/status`, 'PATCH', { status: apiStatus }); await refresh(); });
      return;
    }
    setData(value => ({ ...value, projects: value.projects.map(project => project.id === projectId ? { ...project, status } : project) }));
  };
  const deleteProject = (project: Project) => {
    if (!window.confirm(t('Delete project "{name}"? Related records will be deleted as well.', { name: project.name }))) return;
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/projects/${project.id}`, 'DELETE');
        await refresh();
      });
      return;
    }
    setData(value => ({
      ...value,
      projects: value.projects.filter(item => item.id !== project.id),
      entries: value.entries.filter(entry => entry.projectId !== project.id),
      expenses: value.expenses.filter(expense => expense.projectId !== project.id),
      invoices: value.invoices.filter(invoice => invoice.projectId !== project.id),
      messages: value.messages.filter(message => message.projectId !== project.id),
      milestones: value.milestones.filter(milestone => milestone.projectId !== project.id),
      projectAssignments: value.projectAssignments.filter(assignment => assignment.projectId !== project.id),
      retainerPeriods: value.retainerPeriods.filter(period => period.projectId !== project.id),
      timer: value.timer?.projectId === project.id ? null : value.timer,
    }));
  };
  const save = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); const form = new FormData(event.currentTarget);
    if (apiMode && user) {
      const type = String(form.get('type')) as ProjectType;
      const billingType = ({ 'Hourly': 'Hourly', 'Fixed': 'Fixed', 'Retainer': 'Retainer' } as const)[type];
      runApi(async () => {
        await apiRequest(user, '/api/projects', 'POST', {
          name: String(form.get('name')), clientId: String(form.get('client')), billingType, currency: 'USD',
          budgetCents: Math.round(Number(form.get('budget')) * 100), rateCents: Math.round(Number(form.get('rate')) * 100),
          hourLimit: Number(form.get('limit')) || null, deadline: String(form.get('deadline')),
        });
        await refresh();
        setShowForm(false);
      });
      return;
    }
    setData(value => ({ ...value, projects: [...value.projects, { id: id(), name: String(form.get('name')), clientId: String(form.get('client')), type: form.get('type') as ProjectType, status: 'Discussion', deadline: String(form.get('deadline')), budget: Number(form.get('budget')) || 0, hours: 0, limit: Number(form.get('limit')) || 0, rate: Number(form.get('rate')) || 0, color: ['violet', 'orange', 'blue', 'green'][value.projects.length % 4] }] }));
    setShowForm(false);
  };
  return <div className="page-content"><PageTitle eyebrow="WORKSPACE" title="Projects" description="From the first conversation to a finished project." actions={canManage ? <Button icon={Plus} onClick={() => setShowForm(true)}>{t('New project')}</Button> : undefined} />
    <div className="toolbar"><div className="search-field"><Search size={16} /><input placeholder={t('Search project or client...')} value={query} onChange={event => setQuery(event.target.value)} /></div><label className="select-wrap"><ListFilter size={15} /><select value={typeFilter} onChange={event => setTypeFilter(event.target.value)}><option>{t('All types')}</option><option>{t('Hourly')}</option><option>{t('Fixed')}</option><option>{t('Retainer')}</option></select><ChevronDown size={14} /></label><div className="view-switch">{(['Kanban', 'List'] as const).map(value => <button key={value} className={mode === value ? 'selected' : ''} onClick={() => setMode(value)}>{t(value)}</button>)}</div></div>
    {mode === 'Kanban' ? <div className="kanban-board">{statuses.map(status => <div className="kanban-column" key={status} onDragOver={event => event.preventDefault()} onDrop={event => { const projectId = event.dataTransfer.getData('project'); if (projectId && canManage) changeStatus(projectId, status); }}><div className="kanban-head"><span className={`status-dot ${status.toLowerCase().replaceAll(' ', '-')}`} /><b>{t(status)}</b><span className="count-pill">{filtered.filter(project => project.status === status).length}</span>{canManage && <button className="icon-btn"><Plus size={16} /></button>}</div><div className="kanban-items">{filtered.filter(project => project.status === status).map(project => <ProjectCard key={project.id} project={project} onOpen={() => navigate(`/projects/${project.id}`)} onDragStart={event => event.dataTransfer.setData('project', project.id)} onDelete={() => deleteProject(project)} />)}{canManage && <button className="add-kanban" onClick={() => setShowForm(true)}><Plus size={15} />{t('Add project')}</button>}</div></div>)}</div> : <Card className="table-card"><table><thead><tr><th>{t('Project')}</th><th>{t('Client')}</th><th>{t('Status')}</th><th>{t('Billing type')}</th><th>{t('Hours')}</th><th>{t('Deadline')}</th><th></th></tr></thead><tbody>{filtered.map(project => <tr key={project.id} onClick={() => navigate(`/projects/${project.id}`)}><td><b>{project.name}</b></td><td>{clientName(data.clients, project.clientId)}</td><td><select className="status-select" value={project.status} disabled={!canManage} onClick={event => event.stopPropagation()} onChange={event => changeStatus(project.id, event.target.value as ProjectStatus)}>{statuses.map(status => <option key={status}>{t(status)}</option>)}</select></td><td>{t(project.type)}</td><td>{hoursText(project.hours)}{project.limit ? ` / ${project.limit}` : ''}</td><td>{dateText(project.deadline)}</td><td><ArrowRight size={16} /></td><td><button className="table-action expense-delete" onClick={event => { event.stopPropagation(); deleteProject(project); }}><Trash2 size={13} /></button></td></tr>)}</tbody></table></Card>}
    {showForm && canManage && <Modal title="New project" subtitle={t('THE NEW PROJECT WILL BE CREATED WITH THE "DISCUSSION" STATUS.')} onClose={() => setShowForm(false)}><form className="form-grid" onSubmit={save}><label className="full">{t('Project name')}<input name="name" required placeholder={t('e.g. website for a coffee shop')} /></label><label>{t('Client')}<select name="client" required>{data.clients.map(client => <option key={client.id} value={client.id}>{client.name}</option>)}</select></label><label>{t('Billing type')}<select name="type"><option>{t('Hourly')}</option><option>{t('Fixed')}</option><option>{t('Retainer')}</option></select></label><label>{t('Budget / period amount, $')}<input name="budget" type="number" min="0" defaultValue="0" /></label><label>{t('Deadline')}<input name="deadline" type="date" defaultValue={today()} required /></label><label>{t('Hour limit')}<input name="limit" type="number" min="0" /></label><label>{t('Hourly rate, $')}<input name="rate" type="number" min="0" /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setShowForm(false)}>{t('Cancel')}</Button><Button type="submit">{t('Create project')}</Button></div></form></Modal>}
  </div>;
}

function Proposals() {
  const { data, setData, apiMode, user, runApi, refresh } = useWorkspace();
  const { t } = useI18n();
  const navigate = useNavigate();
  const [query, setQuery] = useState('');
  const [filter, setFilter] = useState('All proposals');
  const [showForm, setShowForm] = useState(false);
  const [items, setItems] = useState([{ id: id(), name: '', quantity: '1', unitPrice: '' }]);
  const filters = ['All proposals', 'Draft', 'Sent', 'Accepted', 'Declined', 'Converted'];
  const visible = data.proposals.filter(proposal =>
    (filter === 'All proposals' || proposal.status === filter) &&
    `${proposal.name} ${clientName(data.clients, proposal.clientId)}`.toLowerCase().includes(query.toLowerCase()));
  const updateStatus = (proposal: Proposal, status: ProposalStatus) => {
    if (apiMode && user) {
      const apiStatus = ({ 'Draft': 'Draft', 'Sent': 'Sent', 'Accepted': 'Accepted', 'Declined': 'Declined', 'Converted': 'Converted' } as const)[status];
      runApi(async () => { await apiRequest(user, `/api/proposals/${proposal.id}/status`, 'PATCH', { status: apiStatus }); await refresh(); });
      return;
    }
    setData(value => ({ ...value, proposals: value.proposals.map(item => item.id === proposal.id ? { ...item, status } : item) }));
  };
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const proposalItems = items.map(item => ({
      id: item.id,
      name: item.name.trim(),
      quantity: Number(item.quantity),
      unitPrice: Number(item.unitPrice),
      amount: Math.round(Number(item.quantity) * Number(item.unitPrice) * 100) / 100,
    }));
    if (proposalItems.some(item => !item.name || item.quantity <= 0 || item.unitPrice <= 0)) return;
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, '/api/proposals', 'POST', {
          clientId: String(form.get('client')),
          name: String(form.get('name')),
          currency: 'USD',
          deadline: String(form.get('deadline')) || null,
          items: proposalItems.map(item => ({ name: item.name, quantity: item.quantity, unitPriceCents: Math.round(item.unitPrice * 100) })),
        });
        await refresh();
        setShowForm(false);
      });
      return;
    }
    setData(value => ({
      ...value,
      proposals: [{
        id: id(),
        clientId: String(form.get('client')),
        projectId: '',
        name: String(form.get('name')),
        status: 'Draft',
        total: proposalItems.reduce((sum, item) => sum + item.amount, 0),
        deadline: String(form.get('deadline')),
        items: proposalItems.map(item => ({ ...item, id: item.id })),
      }, ...value.proposals],
    }));
    setShowForm(false);
  };
  const convert = (proposal: Proposal) => {
    if (apiMode && user) {
      runApi(async () => {
        const project = await apiRequest<{ id: string }>(user, `/api/proposals/${proposal.id}/convert`, 'POST');
        await refresh();
        navigate(`/projects/${project.id}`);
      });
      return;
    }
    const projectId = id();
    const client = data.clients.find(item => item.id === proposal.clientId);
    setData(value => ({
      ...value,
      projects: [{
        id: projectId,
        name: proposal.name,
        clientId: proposal.clientId,
        type: 'Fixed',
        status: 'Discussion',
        deadline: proposal.deadline || today(),
        budget: proposal.total,
        hours: 0,
        limit: 0,
        rate: 0,
        color: client?.color ?? 'violet',
      }, ...value.projects],
      milestones: [...value.milestones, ...proposal.items.map(item => ({
        id: id(),
        projectId,
        name: item.name,
        amount: item.amount,
        status: 'Planned' as const,
        dueOn: proposal.deadline,
        invoiceId: '',
        invoiceNumber: '',
      }))],
      proposals: value.proposals.map(item => item.id === proposal.id ? { ...item, projectId, status: 'Converted' } : item),
    }));
    navigate(`/projects/${projectId}`);
  };
  const total = items.reduce((sum, item) => sum + Math.round(Number(item.quantity || 0) * Number(item.unitPrice || 0) * 100) / 100, 0);
  return <div className="page-content">
    <PageTitle eyebrow={t('WORKSPACE')} title={t('Proposals')} description={t('Estimates for client work — an accepted proposal becomes a project with milestones.')} actions={<Button icon={Plus} onClick={() => { setItems([{ id: id(), name: '', quantity: '1', unitPrice: '' }]); setShowForm(true); }}>{t('New proposal')}</Button>} />
    <div className="toolbar"><div className="search-field"><Search size={16} /><input placeholder={t('Search proposal or client...')} value={query} onChange={event => setQuery(event.target.value)} /></div><span className="muted small-text">{t('{n} proposals', { n: visible.length })}</span></div>
    <Card className="invoice-table-card"><div className="invoice-table-heading"><SectionHeading title="All proposals" /><div className="invoice-filters">{filters.map(value => <button className={filter === value ? 'selected' : ''} onClick={() => setFilter(value)} key={value}>{t(value)}</button>)}</div></div>
      <div className="table-card"><table><thead><tr><th>{t('PROPOSAL')}</th><th>{t('Client')}</th><th>{t('LINE ITEMS')}</th><th>{t('TOTAL')}</th><th>{t('Status')}</th><th>{t('DEADLINE')}</th><th>{t('ACTION')}</th></tr></thead><tbody>
        {visible.map(proposal => <tr key={proposal.id}><td><b>{proposal.name}</b></td><td>{clientName(data.clients, proposal.clientId)}</td><td>{t('{n} line items', { n: proposal.items.length })}</td><td><b>{money(proposal.total)}</b></td><td><StatusBadge>{proposal.status}</StatusBadge></td><td>{dateText(proposal.deadline)}</td><td>
          {proposal.status === 'Draft' && <button className="table-action" onClick={() => updateStatus(proposal, 'Sent')}><Send size={13} />{t('Send')}</button>}
          {proposal.status === 'Sent' && <div className="proposal-actions"><button className="table-action" onClick={() => updateStatus(proposal, 'Accepted')}>{t('Accept')}</button><button className="table-action" onClick={() => updateStatus(proposal, 'Declined')}>{t('Decline')}</button></div>}
          {proposal.status === 'Accepted' && <button className="table-action" onClick={() => convert(proposal)}><ArrowRight size={13} />{t('Convert')}</button>}
          {proposal.status === 'Converted' && <button className="table-action" onClick={() => navigate(`/projects/${proposal.projectId}`)}><ArrowRight size={13} />{t('Open project')}</button>}
          {proposal.status === 'Declined' && <span className="muted">—</span>}
        </td></tr>)}
      </tbody></table>{visible.length === 0 && <div className="empty-note"><FileText size={18} /><div><b>{t('No proposals found')}</b><p>{t('Create a proposal or change the filter.')}</p></div></div>}</div>
    </Card>
    {showForm && <Modal title="New proposal" subtitle="Add line items; their amounts will become milestones of a fixed-price project." onClose={() => setShowForm(false)}>
      <form className="form-grid proposal-form" onSubmit={submit}>
        <label className="full">{t('Proposal name')}<input name="name" required maxLength={160} placeholder={t('e.g. website refresh')} /></label>
        <label>{t('Client')}<select name="client" required>{data.clients.map(client => <option key={client.id} value={client.id}>{client.name}</option>)}</select></label>
        <label>{t('Target deadline')}<input name="deadline" type="date" /></label>
        <div className="proposal-items-editor full"><div className="proposal-items-heading"><b>{t('Line items')}</b><button type="button" className="text-button" onClick={() => setItems(value => [...value, { id: id(), name: '', quantity: '1', unitPrice: '' }])}><Plus size={13} />{t('Add line item')}</button></div>
          {items.map((item, index) => <div className="proposal-item-editor" key={item.id}>
            <label>{t('Name')}<input value={item.name} required maxLength={160} onChange={event => setItems(value => value.map(current => current.id === item.id ? { ...current, name: event.target.value } : current))} /></label>
            <label>{t('Quantity')}<input type="number" min="0.01" step="0.01" value={item.quantity} required onChange={event => setItems(value => value.map(current => current.id === item.id ? { ...current, quantity: event.target.value } : current))} /></label>
            <label>{t('Unit price, $')}<input type="number" min="0.01" step="0.01" value={item.unitPrice} required onChange={event => setItems(value => value.map(current => current.id === item.id ? { ...current, unitPrice: event.target.value } : current))} /></label>
            <button type="button" className="icon-btn" aria-label={t('Delete line item {n}', { n: index + 1 })} disabled={items.length === 1} onClick={() => setItems(value => value.filter(current => current.id !== item.id))}><X size={15} /></button>
          </div>)}
          <div className="proposal-total"><span>{t('Total')}</span><b>{money(total)}</b></div>
        </div>
        <div className="modal-actions"><Button variant="secondary" onClick={() => setShowForm(false)}>{t('Cancel')}</Button><Button type="submit">{t('Create proposal')}</Button></div>
      </form>
    </Modal>}
  </div>;
}

function ProjectCard({ project, onOpen, onDragStart, onDelete }: { project: Project; onOpen: () => void; onDragStart: (event: React.DragEvent) => void; onDelete: () => void }) {
  const { data, apiMode, user, money } = useWorkspace();
  const { t } = useI18n();
  const showMoney = !apiMode || user?.role !== 'Executor';
  const progress = project.limit ? Math.min(100, Math.round(project.hours / project.limit * 100)) : project.status === 'Completed' || project.status === 'Paid' ? 100 : 45;
  return <article className="project-card" draggable onDragStart={onDragStart} onClick={onOpen}><div className="project-card-top"><Avatar name={clientName(data.clients, project.clientId)} color={project.color} /><div style={{ display: 'flex', gap: 4 }}><button className="icon-btn mini-menu" onClick={event => { event.stopPropagation(); onDelete(); }} title={t('Delete project')}><Trash2 size={15} /></button><button className="icon-btn mini-menu" onClick={event => { event.stopPropagation(); onOpen(); }}><MoreHorizontal size={17} /></button></div></div><h3>{project.name}</h3><span className="project-client">{clientName(data.clients, project.clientId)}</span><div className="project-tags"><span className={`type-tag ${project.color}`}>{t(project.type)}</span><span className="deadline-tag"><CalendarDays size={13} />{dateText(project.deadline)}</span></div><div className="project-card-progress"><div><small>{t('Progress')}</small><b>{project.limit ? `${project.hours} / ${project.limit} ${getLang() === 'uk' ? 'год' : 'h'}` : `${progress}%`}</b></div><div className="progress"><i style={{ width: `${progress}%` }} /></div></div><div className="project-card-bottom">{showMoney && <span className="money-small">{money(project.budget)}</span>}<Avatar name={user ? authDisplayName(user) : 'R'} color="dark" small /></div></article>;
}

function Clients() {
  const { data, setData, apiMode, user, runApi, refresh, money } = useWorkspace();
  const { t } = useI18n();
  const [query, setQuery] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [selectedClient, setSelectedClient] = useState<Client | null>(null);
  const [editClient, setEditClient] = useState<Client | null>(null);
  const [openMenuId, setOpenMenuId] = useState<string | null>(null);
  const filtered = data.clients.filter(client => `${client.name} ${client.email} ${client.phone ?? ''}`.toLowerCase().includes(query.toLowerCase()));
  const updateClient = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!editClient) return;
    const form = new FormData(event.currentTarget);
    const request = {
      name: String(form.get('name')),
      company: String(form.get('company') || ''),
      email: String(form.get('email') || ''),
      phone: String(form.get('phone') || ''),
      currency: 'USD',
    };
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/clients/${editClient.id}`, 'PATCH', request);
        await refresh();
        setEditClient(null);
        setSelectedClient(null);
      });
      return;
    }
    setData(value => ({
      ...value,
      clients: value.clients.map(client => client.id === editClient.id
        ? { ...client, ...request, company: request.company || request.name }
        : client),
    }));
    setEditClient(null);
  };
  const deleteClient = (client: Client) => {
    if (!window.confirm(t('Delete client "{name}"?', { name: client.name }))) return;
    setOpenMenuId(null);
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/clients/${client.id}`, 'DELETE');
        await refresh();
        setSelectedClient(null);
      });
      return;
    }
    setData(value => ({ ...value, clients: value.clients.filter(item => item.id !== client.id) }));
    setSelectedClient(null);
  };
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); const form = new FormData(event.currentTarget);
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, '/api/clients', 'POST', {
          name: String(form.get('name')), company: String(form.get('company') || form.get('name')),
          email: String(form.get('email')), phone: String(form.get('phone') || ''), currency: 'USD',
        });
        await refresh();
        setShowForm(false);
      });
      return;
    }
    setData(value => ({ ...value, clients: [...value.clients, { id: id(), name: String(form.get('name')), company: String(form.get('company') || form.get('name')), email: String(form.get('email')), phone: String(form.get('phone') || ''), color: 'green' }] })); setShowForm(false);
  };
  return <div className="page-content">
    <PageTitle eyebrow={t('WORKSPACE')} title={t('Clients')} description={t('Contacts, projects and payments — all in one place.')} actions={<Button icon={Plus} onClick={() => setShowForm(true)}>{t('Add client')}</Button>} />
    <div className="toolbar"><div className="search-field"><Search size={16} /><input placeholder={t('Find a client...')} value={query} onChange={event => setQuery(event.target.value)} /></div><span className="muted small-text">{t('{n} clients', { n: filtered.length })}</span></div>
    <Card className="table-card">
      <table><thead><tr><th>{t('CLIENT')}</th><th>{t('ACTIVE PROJECTS')}</th><th>{t('LIFETIME REVENUE')}</th><th>{t('DEBT')}</th><th>{t('CONTACT')}</th><th></th></tr></thead>
        <tbody>{filtered.map(client => {
          const projects = data.projects.filter(project => project.clientId === client.id);
          const invoices = data.invoices.filter(invoice => projects.some(project => project.id === invoice.projectId));
          const total = invoices.reduce((sum, invoice) => sum + invoice.paid, 0);
          const debt = invoices.reduce((sum, invoice) => sum + invoice.amount - invoice.paid, 0);
          return <tr key={client.id} className="client-row" onClick={() => setSelectedClient(client)}>
            <td><div className="client-cell"><Avatar name={client.name} color={client.color} /><div><b>{client.name}</b><small>{client.company}</small></div></div></td>
            <td>{t('{n} projects', { n: projects.filter(project => !['Completed', 'Paid'].includes(project.status)).length })}</td>
            <td>{money(total)}</td>
            <td className={debt ? 'debt-text' : ''}>{money(debt)}</td>
            <td>{client.email || client.phone || '—'}</td>
            <td className="client-actions" onClick={event => event.stopPropagation()}>
              <button className="icon-btn" aria-label={t('Client menu {name}', { name: client.name })} aria-expanded={openMenuId === client.id} onClick={() => setOpenMenuId(openMenuId === client.id ? null : client.id)}><MoreHorizontal size={17} /></button>
              {openMenuId === client.id && <div className="client-action-menu">
                <button onClick={() => { setOpenMenuId(null); setSelectedClient(client); }}>{t('View card')}</button>
                <button onClick={() => { setOpenMenuId(null); setEditClient(client); }}>{t('Edit details')}</button>
                <button className="danger" onClick={() => deleteClient(client)}>{t('Delete')}</button>
              </div>}
            </td>
          </tr>;
        })}</tbody>
      </table>
    </Card>
    {showForm && <Modal title="New client" onClose={() => setShowForm(false)}><form className="form-grid" onSubmit={submit}><label className="full">{t('Client name')}<input name="name" required placeholder={t('Client or company name')} /></label><label>{t('Company')}<input name="company" placeholder={t('Optional')} /></label><label>Email<input name="email" type="email" required placeholder="name@example.com" /></label><label>{t('Phone')}<input name="phone" type="tel" placeholder={t('+380... (with country code)')} /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setShowForm(false)}>{t('Cancel')}</Button><Button type="submit">{t('Add client')}</Button></div></form></Modal>}
    {editClient && <Modal title="Edit client" onClose={() => setEditClient(null)}><form className="form-grid" onSubmit={updateClient}><label className="full">{t('Client name')}<input name="name" required defaultValue={editClient.name} /></label><label>{t('Company')}<input name="company" defaultValue={editClient.company ?? ''} /></label><label>Email<input name="email" type="email" defaultValue={editClient.email} /></label><label>{t('Phone')}<input name="phone" type="tel" defaultValue={editClient.phone ?? ''} placeholder="+380..." /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setEditClient(null)}>{t('Cancel')}</Button><Button type="submit">{t('Save')}</Button></div></form></Modal>}
    {selectedClient && (() => {
      const projects = data.projects.filter(project => project.clientId === selectedClient.id);
      const invoices = data.invoices.filter(invoice => projects.some(project => project.id === invoice.projectId));
      const paid = invoices.reduce((sum, invoice) => sum + invoice.paid, 0);
      const debt = invoices.reduce((sum, invoice) => sum + invoice.amount - invoice.paid, 0);
      return <Modal title="Client card" subtitle={t('CLIENT INFORMATION')} onClose={() => setSelectedClient(null)}>
        <div className="client-card-header"><Avatar name={selectedClient.name} color={selectedClient.color} /><div><b>{selectedClient.name}</b><span>{selectedClient.company}</span></div></div>
        <div className="client-detail-grid"><div><small>Email</small><b>{selectedClient.email || '—'}</b></div><div><small>{t('Phone')}</small><b>{selectedClient.phone || '—'}</b></div><div><small>{t('Projects')}</small><b>{projects.length}</b></div><div><small>{t('Paid')}</small><b>{money(paid)}</b></div><div><small>{t('Debt')}</small><b className={debt ? 'debt-text' : ''}>{money(debt)}</b></div></div>
        <div className="modal-actions"><Button variant="danger" onClick={() => deleteClient(selectedClient)}>{t('Delete')}</Button><Button variant="secondary" onClick={() => { setEditClient(selectedClient); setSelectedClient(null); }}>{t('Edit details')}</Button><Button onClick={() => setSelectedClient(null)}>{t('Close')}</Button></div>
      </Modal>;
    })()}
  </div>;
}

function TimePage() {
  const { data, setData, apiMode, user, runApi, refresh } = useWorkspace();
  const { t } = useI18n();
  const [projectId, setProjectId] = useState(data.timer?.projectId ?? data.projects[0]?.id ?? '');
  const [note, setNote] = useState(data.timer?.note ?? '');
  const [view, setView] = useState('List');
  const [showEntry, setShowEntry] = useState(false);
  const start = () => {
    if (!projectId) return;
    if (apiMode && user) {
      runApi(async () => { await apiRequest(user, '/api/time/start', 'POST', { projectId, description: note || 'Project work' }); await refresh(); });
      return;
    }
    setData(value => ({ ...value, timer: { projectId, note: note || 'Project work', startedAt: new Date().toISOString() } }));
  };
  const stop = () => {
    if (!data.timer) return;
    if (apiMode && user && data.timer.id) {
      runApi(async () => { await apiRequest(user, `/api/time/${data.timer!.id}/stop`, 'POST'); await refresh(); });
      return;
    }
    const elapsed = Math.max(1 / 60, (Date.now() - new Date(data.timer.startedAt).getTime()) / 3_600_000);
    const rounded = Math.round(elapsed * 100) / 100;
    setData(value => ({ ...value, entries: [{ id: id(), projectId: value.timer!.projectId, note: value.timer!.note, date: today(), hours: rounded, status: 'Confirmed' }, ...value.entries], projects: value.projects.map(project => project.id === value.timer!.projectId ? { ...project, hours: Math.round((project.hours + rounded) * 100) / 100 } : project), timer: null }));
  };
  const addManualEntry = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const hours = Number(form.get('hours'));
    const selectedProjectId = String(form.get('project'));
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, '/api/time', 'POST', {
          projectId: selectedProjectId, description: String(form.get('note')), hours,
          startedAt: new Date(`${String(form.get('date'))}T12:00:00Z`).toISOString(),
        });
        await refresh();
        setShowEntry(false);
      });
      return;
    }
    setData(value => ({ ...value,
      entries: [{ id: id(), projectId: selectedProjectId, note: String(form.get('note')), date: String(form.get('date')), hours, status: 'Confirmed' }, ...value.entries],
      projects: value.projects.map(project => project.id === selectedProjectId ? { ...project, hours: Math.round((project.hours + hours) * 100) / 100 } : project),
    }));
    setShowEntry(false);
  };
  const invoiceFromHours = () => {
    const project = data.projects.find(item => item.type === 'Hourly' && data.entries.some(entry => entry.projectId === item.id && entry.status === 'Confirmed'));
    if (!project) { window.alert(t('NO CONFIRMED HOURS FOR AN HOURLY PROJECT.')); return; }
    const billableEntries = data.entries.filter(entry => entry.projectId === project.id && entry.status === 'Confirmed');
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, '/api/invoices', 'POST', {
          clientId: project.clientId, projectId: project.id, totalCents: 1, currency: 'USD',
          dueOn: new Date(Date.now() + 14 * 86_400_000).toISOString().slice(0, 10),
          timeEntryIds: billableEntries.map(entry => entry.id),
        });
        await refresh();
      });
      return;
    }
    const amount = Math.round(billableEntries.reduce((sum, entry) => sum + entry.hours * project.rate, 0) * 100) / 100;
    if (amount <= 0) { window.alert(t('HOURLY RATE IS NOT SET FOR THIS PROJECT.')); return; }
    const nextNo = Math.max(0, ...data.invoices.map(invoice => Number(invoice.number.split('-').pop()) || 0)) + 1;
    setData(value => ({
      ...value,
      invoices: [{ id: id(), number: `INV-2026-${String(nextNo).padStart(3, '0')}`, projectId: project.id, amount, status: 'Draft', issued: today(), due: new Date(Date.now() + 14 * 86_400_000).toISOString().slice(0, 10), paid: 0 }, ...value.invoices],
      entries: value.entries.map(entry => billableEntries.some(item => item.id === entry.id) ? { ...entry, status: 'Billed' } : entry),
    }));
  };
  const total = data.entries.reduce((sum, entry) => sum + entry.hours, 0);
  const exportCsv = () => downloadCsv('time-entries.csv', ['Date,Project,Description,Hours,Status', ...data.entries.map(entry => { const project = data.projects.find(item => item.id === entry.projectId); return [entry.date, project?.name ?? '', entry.note, entry.hours, entry.status].map(csvCell).join(','); })]);
  const weekDays = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];
  const canInvoice = !apiMode || user?.role !== 'Executor';
  return <div className="page-content"><PageTitle eyebrow="TIME TRACKING" title="Time" description="Focus on the work — we'll record the time." actions={<><Button variant="secondary" icon={Plus} onClick={() => setShowEntry(true)}>{t('Add entry')}</Button>{canInvoice && <Button icon={CircleDollarSign} onClick={invoiceFromHours}>{t('Invoice from hours')}</Button>}<Button variant="secondary" icon={ArrowDownToLine} onClick={exportCsv}>{t('Export CSV')}</Button></>} />
    <Card className="timer-card"><div className="timer-card-left"><div className="timer-orbit"><Timer size={23} /></div><div><span className="eyebrow">{t('CURRENT TIMER')}</span><h2>{data.timer ? t('GREAT WORK. KEEP GOING!') : t('WHAT ARE YOU WORKING ON?')}</h2><p>{data.timer ? t('THE TIMER WILL RESUME AFTER A PAGE REFRESH.') : t('PICK A PROJECT AND START THE TIMER')}</p></div></div><div className="timer-controls"><input className="timer-note" aria-label="Work description" placeholder="Опис задачі" value={note} disabled={apiMode && !!data.timer} onChange={event => { setNote(event.target.value); if (data.timer) setData(value => ({ ...value, timer: value.timer ? { ...value.timer, note: event.target.value } : null })); }} /><select aria-label="Project for the timer" value={data.timer?.projectId ?? projectId} onChange={event => setProjectId(event.target.value)} disabled={!!data.timer}>{data.projects.map(project => <option key={project.id} value={project.id}>{project.name} · {clientName(data.clients, project.clientId)}</option>)}</select>{data.timer ? <><b className="timer-live"><TimerClock startedAt={data.timer.startedAt} /></b><Button variant="danger" icon={Pause} onClick={stop}>{t('Stop')}</Button></> : <Button icon={Play} onClick={start}>{t('Start')}</Button>}</div></Card>
    <div className="time-summary"><Card><span>{t('THIS WEEK')}</span><b>{hoursText(total)}</b><small>Logged time</small></Card><Card><span>{t('BILLABLE')}</span><b>{hoursText(data.entries.filter(entry => entry.status === 'Confirmed').reduce((sum, entry) => sum + entry.hours, 0))}</b><small>Uninvoiced hours</small></Card><Card><span>{t('DAILY AVERAGE')}</span><b>{hoursText(total / 5)}</b><small>Over the last 5 days</small></Card></div>
    <div className="toolbar time-toolbar"><div className="segmented">{(['List', 'Calendar', 'Timesheet'] as const).map(value => <button key={value} className={view === value ? 'selected' : ''} onClick={() => setView(value)}>{t(value)}</button>)}</div><div className="week-controls"><button className="icon-btn"><ChevronLeft size={17} /></button><button className="week-label"><CalendarDays size={15} /> 30 Nov — 6 Dec 2026</button><button className="icon-btn"><ChevronRight size={17} /></button></div></div>
    {view === 'List' ? <Card className="table-card"><table><thead><tr><th>{t('DATE')}</th><th>{t('PROJECT')}</th><th>{t('DESCRIPTION')}</th><th>{t('HOURS')}</th><th>{t('STATUS')}</th></tr></thead><tbody>{data.entries.map(entry => { const project = data.projects.find(item => item.id === entry.projectId); return <tr key={entry.id}><td>{dateText(entry.date)}</td><td><b>{project?.name}</b><small className="table-sub">{project ? clientName(data.clients, project.clientId) : ''}</small></td><td>{entry.note}</td><td><b>{hoursText(entry.hours)}</b></td><td><StatusBadge>{entry.status}</StatusBadge></td></tr>; })}</tbody></table></Card> : view === 'Timesheet' ? <Card className="table-card"><table><thead><tr><th>{t('PROJECT')}</th>{weekDays.map(day => <th key={day}>{t(day)}</th>)}<th>{t('TOTAL')}</th></tr></thead><tbody>{data.projects.map(project => <tr key={project.id}><td><b>{project.name}</b></td>{weekDays.map((day, index) => <td key={day}>{(data.entries.filter(entry => entry.projectId === project.id)[index]?.hours ?? 0).toLocaleString(getLocale())}</td>)}<td><b>{hoursText(data.entries.filter(entry => entry.projectId === project.id).reduce((sum, entry) => sum + entry.hours, 0))}</b></td></tr>)}</tbody></table></Card> : <Card className="calendar-card"><div className="calendar-grid">{weekDays.map((day, index) => { const entry = data.entries[index % Math.max(1, data.entries.length)]; return <div className="calendar-day" key={day}><b>{t(day)}</b><small>{index + 1} {t('Dec')}</small>{entry && <div className={`calendar-event ${data.projects.find(item => item.id === entry.projectId)?.color}`}><b>{data.projects.find(item => item.id === entry.projectId)?.name}</b><span>{hoursText(entry.hours)}</span></div>}</div>; })}</div></Card>}
    {showEntry && <Modal title="New time entry" onClose={() => setShowEntry(false)}><form className="form-grid" onSubmit={addManualEntry}><label className="full">{t('Project')}<select name="project" required>{data.projects.map(project => <option key={project.id} value={project.id}>{project.name} · {clientName(data.clients, project.clientId)}</option>)}</select></label><label className="full">{t('Work description')}<input name="note" required placeholder={t('What was done?')} /></label><label>{t('Date')}<input name="date" type="date" defaultValue={today()} required /></label><label>{t('Hours')}<input name="hours" type="number" min="0.01" max="24" step="0.01" required /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setShowEntry(false)}>{t('Cancel')}</Button><Button type="submit">{t('Save entry')}</Button></div></form></Modal>}
  </div>;
}

function Finance() {
  const { data, setData, apiMode, user, runApi, refresh, money } = useWorkspace();
  const { t } = useI18n();
  const [filter, setFilter] = useState('All invoices');
  const [showForm, setShowForm] = useState(false);
  const [showExpenseForm, setShowExpenseForm] = useState(false);
  const [paymentInvoice, setPaymentInvoice] = useState<Invoice | null>(null);
  const [expenseFrom, setExpenseFrom] = useState(() => { const date = new Date(); return `${date.getUTCFullYear()}-${String(date.getUTCMonth() + 1).padStart(2, '0')}-01`; });
  const [expenseTo, setExpenseTo] = useState(today);
  const [expenseCategory, setExpenseCategory] = useState('All categories');
  const paidTotal = data.payments.reduce((sum, payment) => sum + payment.amount, 0);
  const open = data.invoices.filter(invoice => ['Sent', 'Partial'].includes(invoice.status));
  const expected = open.filter(invoice => invoice.due >= today()).reduce((sum, invoice) => sum + invoice.amount - invoice.paid, 0);
  const overdue = open.filter(invoice => invoice.due < today()).reduce((sum, invoice) => sum + invoice.amount - invoice.paid, 0);
  const filtered = data.invoices.filter(invoice => filter === 'All invoices' || (filter === 'Overdue' ? invoice.due < today() && ['Sent', 'Partial'].includes(invoice.status) : invoice.status === filter));
  const filteredExpenses = data.expenses.filter(expense =>
    (!expenseFrom || expense.spentOn >= expenseFrom) &&
    (!expenseTo || expense.spentOn <= expenseTo) &&
    (expenseCategory === 'All categories' || expense.category === expenseCategory));
  const expensesTotal = filteredExpenses.reduce((sum, expense) => sum + expense.amount, 0);
  const sendInvoice = (invoiceId: string) => {
    if (apiMode && user) {
      runApi(async () => { await apiRequest(user, `/api/invoices/${invoiceId}/send`, 'PATCH'); await refresh(); });
      return;
    }
    setData(value => ({
      ...value,
      invoices: value.invoices.map(invoice => invoice.id === invoiceId ? { ...invoice, status: 'Sent' } : invoice),
      retainerPeriods: value.retainerPeriods.map(period => period.invoiceId === invoiceId ? { ...period, status: 'Sent' } : period),
    }));
  };
  const submitPayment = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!paymentInvoice) return;
    const form = new FormData(event.currentTarget);
    const amount = Math.round(Number(form.get('amount')) * 100) / 100;
    const balance = paymentInvoice.amount - paymentInvoice.paid;
    if (amount <= 0 || amount > balance) return;
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/invoices/${paymentInvoice.id}/payments`, 'POST', {
          amountCents: Math.round(amount * 100), paidOn: String(form.get('paidOn')), note: null,
        });
        await refresh();
        setPaymentInvoice(null);
      });
      return;
    }
    const paid = paymentInvoice.paid + amount;
    setData(value => ({
      ...value,
      payments: [...value.payments, { id: id(), invoiceId: paymentInvoice.id, amount, paidOn: String(form.get('paidOn')) }],
      invoices: value.invoices.map(invoice => invoice.id === paymentInvoice.id ? { ...invoice, paid, status: paid >= invoice.amount ? 'Paid' : 'Partial' } : invoice),
      milestones: paid >= paymentInvoice.amount
        ? value.milestones.map(milestone => milestone.invoiceId === paymentInvoice.id ? { ...milestone, status: 'Paid' } : milestone)
        : value.milestones,
      retainerPeriods: value.retainerPeriods.map(period => period.invoiceId === paymentInvoice.id
        ? { ...period, status: paid >= paymentInvoice.amount ? 'Paid' : 'Partial' }
        : period),
    }));
    setPaymentInvoice(null);
  };
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const projectId = String(form.get('project'));
    if (apiMode && user) {
      const project = data.projects.find(item => item.id === projectId);
      if (!project) return;
      runApi(async () => {
        await apiRequest(user, '/api/invoices', 'POST', {
          clientId: project.clientId, projectId, totalCents: Math.round(Number(form.get('amount')) * 100),
          currency: 'USD', dueOn: String(form.get('due')),
        });
        await refresh();
        setShowForm(false);
      });
      return;
    }
    const maxNo = Math.max(0, ...data.invoices.map(invoice => Number(invoice.number.split('-').pop()) || 0));
    setData(value => ({ ...value, invoices: [{ id: id(), number: `INV-2026-${String(maxNo + 1).padStart(3, '0')}`, projectId, amount: Number(form.get('amount')), status: 'Draft', issued: today(), due: String(form.get('due')), paid: 0 }, ...value.invoices] }));
    setShowForm(false);
  };
  const exportCsv = () => downloadCsv('invoices.csv', ['Number,Project,Client,Amount,Status,Issued,Due', ...data.invoices.map(invoice => { const project = data.projects.find(item => item.id === invoice.projectId); return [invoice.number, project?.name ?? '', project ? clientName(data.clients, project.clientId) : '', invoice.amount, invoice.status, invoice.issued, invoice.due].map(csvCell).join(','); })]);
  const submitExpense = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const projectId = String(form.get('project') || '');
    const amountCents = Math.round(Number(form.get('amount')) * 100);
    if (amountCents <= 0) return;
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, '/api/expenses', 'POST', {
          projectId: projectId || null,
          description: String(form.get('description')),
          category: String(form.get('category')),
          amountCents,
          currency: 'USD',
          spentOn: String(form.get('spentOn')),
        });
        await refresh();
        setShowExpenseForm(false);
      });
      return;
    }
    setData(value => ({
      ...value,
      expenses: [{
        id: id(),
        projectId: projectId || null,
        description: String(form.get('description')),
        category: String(form.get('category')) as ExpenseCategory,
        amount: amountCents / 100,
        currency: 'USD',
        spentOn: String(form.get('spentOn')),
      }, ...value.expenses],
    }));
    setShowExpenseForm(false);
  };
  const deleteExpense = (expense: Expense) => {
    if (!window.confirm(t('Delete expense "{name}"?', { name: expense.description }))) return;
    if (apiMode && user) {
      runApi(async () => { await apiRequest(user, `/api/expenses/${expense.id}`, 'DELETE'); await refresh(); });
      return;
    }
    setData(value => ({ ...value, expenses: value.expenses.filter(item => item.id !== expense.id) }));
  };
  const exportExpensesCsv = () => downloadCsv('expenses.csv', [
    'Date,Description,Category,Project,Amount,Currency',
    ...filteredExpenses.map(expense => [
      expense.spentOn,
      expense.description,
      expenseCategoryText(expense.category),
      data.projects.find(project => project.id === expense.projectId)?.name ?? '',
      expense.amount.toFixed(2),
      expense.currency,
    ].map(csvCell).join(',')),
  ]);
  return <div className="page-content"><PageTitle eyebrow="MONEY & INVOICES" title="Finance" description="A clear picture of revenue, expected payments, invoices and expenses." actions={<><Button variant="secondary" icon={ArrowDownToLine} onClick={exportCsv}>{t('Export invoices')}</Button><Button variant="secondary" icon={Plus} onClick={() => setShowExpenseForm(true)}>{t('Add expense')}</Button><Button icon={Plus} onClick={() => setShowForm(true)}>{t('New invoice')}</Button></>} />
    <div className="stat-grid finance-stats"><StatCard label="Revenue" value={money(paidTotal)} note="Payments received" icon={CircleDollarSign} tone="green" /><StatCard label="Expected" value={money(expected)} note="Active invoices" icon={ArrowDownToLine} tone="blue" /><StatCard label="Overdue debt" value={money(overdue)} note="Remind the client" icon={CalendarDays} tone="red" /></div>
    <div className="finance-overview"><Card className="finance-chart-card"><SectionHeading title="Monthly revenue" action={<button className="select-like">{new Date().getFullYear()} <ChevronDown size={14} /></button>} /><div className="finance-chart-total">{money(paidTotal)} <small>{t('all time')}</small></div><div className="finance-bars">{Array.from({ length: 12 }, (_, i) => { const monthTotal = data.payments.filter(payment => { const date = new Date(`${payment.paidOn}T12:00:00`); return date.getFullYear() === new Date().getFullYear() && date.getMonth() === i; }).reduce((sum, payment) => sum + payment.amount, 0); const max = Math.max(1, ...data.payments.map(payment => payment.amount)); return <div key={i}><i style={{ height: `${Math.max(3, monthTotal / max * 100)}%` }} /><small>{MONTH_LETTERS[getLang()][i]}</small></div>; })}</div></Card>
      <Card className="breakdown-card"><SectionHeading title="Revenue by client" action={<button className="icon-btn"><MoreHorizontal size={17} /></button>} />{data.clients.map(client => { const paid = data.invoices.filter(invoice => data.projects.find(project => project.id === invoice.projectId)?.clientId === client.id).reduce((sum, invoice) => sum + invoice.paid, 0); return <div className="breakdown-row" key={client.id}><Avatar name={client.name} color={client.color} small /><span>{client.name}</span><b>{money(paid)}</b></div>; })}<div className="breakdown-note">The total includes payments from all related projects.</div></Card></div>
    <Card className="expense-card"><div className="invoice-table-heading"><SectionHeading title="Expenses" action={<b className="expense-total">{money(expensesTotal)}</b>} /><div className="expense-tools"><label>{t('From')}<input aria-label="Expenses from" type="date" value={expenseFrom} onChange={event => setExpenseFrom(event.target.value)} /></label><label>{t('To')}<input aria-label="Expenses to" type="date" value={expenseTo} onChange={event => setExpenseTo(event.target.value)} /></label><label>{t('Category')}<select aria-label="Expense category" value={expenseCategory} onChange={event => setExpenseCategory(event.target.value)}><option>{t('All categories')}</option>{expenseCategories.map(category => <option key={category.value} value={category.value}>{t(category.label)}</option>)}</select></label><Button variant="secondary" icon={ArrowDownToLine} onClick={exportExpensesCsv}>{t('Export CSV')}</Button></div></div>
      <div className="table-card"><table><thead><tr><th>{t('DATE')}</th><th>{t('DESCRIPTION')}</th><th>{t('CATEGORY')}</th><th>{t('PROJECT')}</th><th>{t('AMOUNT')}</th><th>{t('ACTION')}</th></tr></thead><tbody>
        {filteredExpenses.map(expense => <tr key={expense.id}><td>{dateText(expense.spentOn)}</td><td><b>{expense.description}</b></td><td>{t(expenseCategoryText(expense.category))}</td><td>{data.projects.find(project => project.id === expense.projectId)?.name ?? 'General'}</td><td><b>{money(expense.amount)}</b></td><td><button className="table-action expense-delete" onClick={() => deleteExpense(expense)}><Trash2 size={13} />{t('Delete')}</button></td></tr>)}
      </tbody></table>{filteredExpenses.length === 0 && <div className="empty-note"><CircleDollarSign size={18} /><div><b>No expenses for this period</b><p>Add an expense or change the filters.</p></div></div>}</div>
    </Card>
    <Card className="invoice-table-card"><div className="invoice-table-heading"><SectionHeading title="Invoices" /><div className="invoice-filters">{(['All invoices', 'Draft', 'Sent', 'Partial', 'Paid', 'Overdue'] as const).map(value => <button className={filter === value ? 'selected' : ''} onClick={() => setFilter(value)} key={value}>{t(value)}</button>)}</div></div><div className="table-card"><table><thead><tr><th>{t('NUMBER')}</th><th>{t('CLIENT AND PROJECT')}</th><th>{t('AMOUNT')}</th><th>{t('STATUS')}</th><th>{t('ISSUED')}</th><th>{t('DUE')}</th><th>{t('ACTION')}</th></tr></thead><tbody>{filtered.map(invoice => { const project = data.projects.find(item => item.id === invoice.projectId); const status = invoice.due < today() && ['Sent', 'Partial'].includes(invoice.status) ? 'Overdue' : invoice.status; return <tr key={invoice.id}><td><b>{invoice.number}</b></td><td><b>{project ? clientName(data.clients, project.clientId) : '—'}</b><small className="table-sub">{project?.name}</small></td><td><b>{money(invoice.amount)}</b>{invoice.paid > 0 && <small className="table-sub">{t('Paid {amount}', { amount: money(invoice.paid) })}</small>}</td><td><StatusBadge>{status}</StatusBadge></td><td>{dateText(invoice.issued)}</td><td>{dateText(invoice.due)}</td><td>{invoice.status === 'Draft' ? <button className="table-action" onClick={() => sendInvoice(invoice.id)}><Send size={13} />{t('Send')}</button> : invoice.status !== 'Paid' ? <button className="table-action" onClick={() => setPaymentInvoice(invoice)}><CircleDollarSign size={13} />{t('Add payment')}</button> : <span className="muted">—</span>}</td></tr>; })}</tbody></table></div></Card>
    {showForm && <Modal title="New invoice" subtitle={t('THE INVOICE IS CREATED AS A DRAFT. YOU CAN SEND IT TO THE CLIENT LATER.')} onClose={() => setShowForm(false)}><form className="form-grid" onSubmit={submit}><label className="full">{t('Project')}<select name="project" required>{data.projects.map(project => <option key={project.id} value={project.id}>{project.name} · {clientName(data.clients, project.clientId)}</option>)}</select></label><label>{t('Amount, $')}<input name="amount" type="number" min="1" step="0.01" required /></label><label>{t('Due date')}<input name="due" type="date" defaultValue="2026-12-15" required /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setShowForm(false)}>{t('Cancel')}</Button><Button type="submit">{t('Create draft')}</Button></div></form></Modal>}
    {showExpenseForm && <Modal title="New expense" subtitle={t('AN EXPENSE TIED TO A PROJECT AFFECTS ITS MARGIN.')} onClose={() => setShowExpenseForm(false)}><form className="form-grid" onSubmit={submitExpense}><label className="full">{t('Description')}<input name="description" maxLength={200} required placeholder={t('e.g. cloud hosting')} /></label><label className="full">{t('Project')}<select name="project"><option value="">{t('General expense')}</option>{data.projects.map(project => <option key={project.id} value={project.id}>{project.name}</option>)}</select></label><label>{t('Category')}<select name="category" defaultValue="Software">{expenseCategories.map(category => <option key={category.value} value={category.value}>{t(category.label)}</option>)}</select></label><label>{t('Amount, $')}<input name="amount" type="number" min="0.01" step="0.01" required /></label><label>{t('Expense date')}<input name="spentOn" type="date" defaultValue={today()} required /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setShowExpenseForm(false)}>{t('Cancel')}</Button><Button type="submit">{t('Save expense')}</Button></div></form></Modal>}
    {paymentInvoice && <Modal title={t('Payment for {number}', { number: paymentInvoice.number })} subtitle={t('Amount due {amount}.', { amount: money(paymentInvoice.amount - paymentInvoice.paid) })} onClose={() => setPaymentInvoice(null)}><form className="form-grid" onSubmit={submitPayment}><label>{t('Amount, $')}<input name="amount" type="number" min="0.01" max={paymentInvoice.amount - paymentInvoice.paid} step="0.01" defaultValue={paymentInvoice.amount - paymentInvoice.paid} required /></label><label>{t('Payment date')}<input name="paidOn" type="date" defaultValue={today()} required /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setPaymentInvoice(null)}>{t('Cancel')}</Button><Button type="submit">{t('Save payment')}</Button></div></form></Modal>}
  </div>;
}

function ProjectDetail() {
  const { projectId = '' } = useParams();
  const { data, setData, apiMode, user, runApi, refresh, money } = useWorkspace();
  const { t } = useI18n();
  const isExecutor = apiMode && user?.role === 'Executor';
  const navigate = useNavigate();
  const [tab, setTab] = useState('Overview');
  const [chatText, setChatText] = useState('');
  const [showActions, setShowActions] = useState(false);
  const [showRename, setShowRename] = useState(false);
  const project = data.projects.find(item => item.id === projectId);
  if (!project) return <div className="page-content"><PageTitle title="Project not found" /><Button variant="secondary" onClick={() => navigate('/projects')}>{t('All projects')}</Button></div>;
  const projectEntries = data.entries.filter(entry => entry.projectId === project.id);
  const projectInvoices = data.invoices.filter(invoice => invoice.projectId === project.id);
  const projectAssignments = data.projectAssignments.filter(assignment => assignment.projectId === project.id);
  const teamCost = projectAssignments.reduce((total, assignment) => {
    const hours = projectEntries.filter(entry => entry.userId === assignment.userId).reduce((sum, entry) => sum + entry.hours, 0);
    return total + hours * assignment.costRate;
  }, 0);
  const projectExpenses = data.expenses.filter(expense => expense.projectId === project.id);
  const projectExpenseTotal = projectExpenses.reduce((sum, expense) => sum + expense.amount, 0);
  const received = projectInvoices.reduce((sum, invoice) => sum + invoice.paid, 0);
  const projectMargin = received - teamCost - projectExpenseTotal;
  const progress = project.limit ? Math.min(100, Math.round(project.hours / project.limit * 100)) : project.status === 'Completed' ? 100 : 50;
  const postMessage = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!chatText.trim()) return;
    if (apiMode && user) {
      const message = chatText.trim();
      runApi(async () => {
        await apiRequest(user, `/api/projects/${project.id}/messages`, 'POST', { message });
        await refresh();
        setChatText('');
      });
      return;
    }
    setData(value => ({ ...value, messages: [...value.messages, { id: id(), projectId: project.id, author: 'Roman', message: chatText.trim(), time: new Date().toLocaleTimeString(getLocale(), { hour: '2-digit', minute: '2-digit' }) }] }));
    setChatText('');
  };
  const client = clientName(data.clients, project.clientId);
  const handleRename = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const newName = String(form.get('name')).trim();
    if (!newName) return;
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/projects/${project.id}`, 'PATCH', { name: newName });
        await refresh();
        setShowRename(false);
      });
      return;
    }
    setData(value => ({ ...value, projects: value.projects.map(item => item.id === project.id ? { ...item, name: newName } : item) }));
    setShowRename(false);
  };
  const handleDelete = () => {
    if (!window.confirm(t('Delete project "{name}"? Related records will be deleted as well.', { name: project.name }))) return;
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/projects/${project.id}`, 'DELETE');
        navigate('/projects');
      });
      return;
    }
    setData(value => ({
      ...value,
      projects: value.projects.filter(item => item.id !== project.id),
      entries: value.entries.filter(entry => entry.projectId !== project.id),
      expenses: value.expenses.filter(expense => expense.projectId !== project.id),
      invoices: value.invoices.filter(invoice => invoice.projectId !== project.id),
      messages: value.messages.filter(message => message.projectId !== project.id),
      milestones: value.milestones.filter(milestone => milestone.projectId !== project.id),
      projectAssignments: value.projectAssignments.filter(assignment => assignment.projectId !== project.id),
      retainerPeriods: value.retainerPeriods.filter(period => period.projectId !== project.id),
      timer: value.timer?.projectId === project.id ? null : value.timer,
    }));
    navigate('/projects');
  };
  const tabs = isExecutor ? ['Overview', 'Time', 'Chat'] : ['Overview', ...(project.type === 'Fixed' ? ['Milestones'] : project.type === 'Retainer' ? ['Periods'] : ['Time']), 'Invoices', 'Team', 'Chat'];
  return <div className="page-content"><button className="back-link" onClick={() => navigate('/projects')}><ChevronLeft size={15} /> {t('All projects')}</button><PageTitle eyebrow={client} title={project.name} description={`${t(project.type)} · Due ${dateText(project.deadline)}`} actions={<><Button variant="secondary" icon={Timer} onClick={() => navigate('/time')}>{t('Log time')}</Button>{!isExecutor && <Button icon={Plus} onClick={() => navigate('/finance')}>{t('Create invoice')}</Button>}</>} />
    <div className="project-detail-status"><StatusBadge>{project.status}</StatusBadge><span className={`type-tag ${project.color}`}>{t(project.type)}</span><div style={{ position: 'relative' }}><button className="select-like" onClick={() => setShowActions(!showActions)}><MoreHorizontal size={17} /> {t('Actions')}</button>{showActions && <div className="client-action-menu" style={{ top: '100%', right: 0 }}><button onClick={() => { setShowActions(false); setShowRename(true); }}>{t('Rename')}</button><button className="danger" onClick={() => { setShowActions(false); handleDelete(); }}>{t('Delete')}</button></div>}</div></div>
    <div className="detail-stats">{isExecutor
      ? <div><small>LOGGED</small><b>{hoursText(project.hours)}</b><span>Your time entries</span></div>
      : <><div><small>BUDGET</small><b>{money(project.budget)}</b><span>Project value</span></div><div><small>INVOICED</small><b>{money(projectInvoices.reduce((sum, invoice) => sum + invoice.amount, 0))}</b><span>{t('{n} invoices', { n: projectInvoices.length })}</span></div><div><small>PAID</small><b>{money(received)}</b><span>Payments received</span></div><div><small>LOGGED</small><b>{hoursText(project.hours)}</b><span>{project.limit ? `${progress}% of limit` : 'Time analytics'}</span></div><div><small>EFFECTIVE RATE</small><b>{money(project.rate || (project.hours ? project.budget / project.hours : 0))}/hr</b><span>Computed rate</span></div><div><small>PROJECT MARGIN</small><b>{money(projectMargin)}</b><span>Payments − team cost − {money(projectExpenseTotal)} expenses</span></div></>}</div>
    <div className="project-tabs">{tabs.map(value => <button key={value} className={tab === value ? 'active' : ''} onClick={() => setTab(value)}>{t(value)}</button>)}</div>
    {tab === 'Chat' ? <Card className="project-chat"><div className="chat-messages">{data.messages.filter(message => message.projectId === project.id).map(message => <div className="chat-message" key={message.id}><Avatar name={message.author} color="violet" small /><div><div className="chat-author"><b>{message.author}</b><small>{message.time}</small></div><p>{message.message}</p></div></div>)}</div><form className="chat-form" onSubmit={postMessage}><input value={chatText} onChange={event => setChatText(event.target.value)} placeholder={t('Type a message...')} /><button className="send-button" aria-label={t('Send message')}><Send size={16} /></button></form></Card>
      : tab === 'Invoices' ? <Card className="table-card"><table><thead><tr><th>{t('NUMBER')}</th><th>{t('AMOUNT')}</th><th>{t('STATUS')}</th><th>{t('DUE')}</th></tr></thead><tbody>{projectInvoices.map(invoice => <tr key={invoice.id}><td>{invoice.number}</td><td>{money(invoice.amount)}</td><td><StatusBadge>{invoice.status}</StatusBadge></td><td>{dateText(invoice.due)}</td></tr>)}</tbody></table></Card>
      : tab === 'Milestones' ? <MilestonesTab projectId={project.id} />
      : tab === 'Periods' ? <RetainerPeriodsTab projectId={project.id} />
      : tab === 'Team' ? <ProjectTeamTab projectId={project.id} assignments={projectAssignments} entries={projectEntries} />
      : tab === 'Time' ? <Card className="table-card"><table><thead><tr><th>{t('DATE')}</th><th>{t('DESCRIPTION')}</th><th>{t('HOURS')}</th><th>{t('STATUS')}</th></tr></thead><tbody>{projectEntries.map(entry => <tr key={entry.id}><td>{dateText(entry.date)}</td><td>{entry.note}</td><td>{hoursText(entry.hours)}</td><td><StatusBadge>{entry.status}</StatusBadge></td></tr>)}</tbody></table></Card>
      : <div className="project-overview-grid"><Card><SectionHeading title={tab === 'Milestones' ? 'Payment milestones' : tab === 'Periods' ? 'Retainer periods' : 'Project overview'} /><div className="overview-copy"><p>{tab === 'Overview' ? `Project ${project.name} runs on a ${t(project.type).toLowerCase()} model.` : tab === 'Milestones' ? 'Split the budget into milestones and invoice for completed work.' : tab === 'Periods' ? 'Recurring payments and hours are tracked separately.' : 'Logged hours and the remaining limit.'}</p><div className="progress"><i style={{ width: `${progress}%` }} /></div><div className="overview-metrics"><span>{hoursText(project.hours)} used</span>{!isExecutor && <b>{project.limit ? `${project.limit} hr limit` : money(project.budget)}</b>}</div></div></Card><Card><SectionHeading title="Recent activity" />{projectEntries.slice(0, 3).map(entry => <Activity key={entry.id} icon={<Clock3 size={15} />} title={`${hoursText(entry.hours)} · ${entry.note}`} text={`${dateText(entry.date)} · ${entry.userId === user?.userId ? 'You' : 'Team'}`} tone="blue" />)}{!projectEntries.length && <p className="muted">No events yet.</p>}</Card></div>}
    {showRename && <Modal title="Rename project" subtitle="Enter a new project name." onClose={() => setShowRename(false)}><form className="form-grid" onSubmit={handleRename}><label className="full">{t('Project name')}<input name="name" defaultValue={project.name} required maxLength={160} /></label><div className="modal-actions"><Button variant="secondary" onClick={() => setShowRename(false)}>{t('Cancel')}</Button><button type="submit" className="button button-primary">{t('Save')}</button></div></form></Modal>}
  </div>;
}

function RetainerPeriodsTab({ projectId }: { projectId: string }) {
  const { data, setData, user, apiMode, runApi, refresh, money } = useWorkspace();
  const { t } = useI18n();
  const project = data.projects.find(item => item.id === projectId);
  const periods = data.retainerPeriods.filter(period => period.projectId === projectId);
  const [checking, setChecking] = useState(false);

  useEffect(() => {
    if (!project || project.type !== 'Retainer' || project.budget <= 0) return;
    const now = new Date();
    const startOn = `${now.getUTCFullYear()}-${String(now.getUTCMonth() + 1).padStart(2, '0')}-01`;
    if (apiMode && user) {
      setChecking(true);
      runApi(async () => {
        try {
          await apiRequest(user, `/api/projects/${projectId}/retainer-periods/ensure-current`, 'POST');
          await refresh();
        } finally {
          setChecking(false);
        }
      });
      return;
    }

    if (data.retainerPeriods.some(period => period.projectId === projectId && period.startOn === startOn)) return;
    const endDate = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth() + 1, 0));
    const invoiceDue = new Date(endDate.getTime() + 14 * 86_400_000).toISOString().slice(0, 10);
    const invoiceNumberIndex = Math.max(0, ...data.invoices.map(invoice => Number(invoice.number.split('-').pop()) || 0)) + 1;
    const invoiceNumber = `INV-${now.getUTCFullYear()}-${String(invoiceNumberIndex).padStart(3, '0')}`;
    const invoiceId = id();
    const period: RetainerPeriod = {
      id: id(), projectId, startOn, endOn: endDate.toISOString().slice(0, 10),
      amount: project.budget, hoursIncluded: project.limit,
      hoursLogged: data.entries.filter(entry => entry.projectId === projectId && entry.date >= startOn && entry.date <= endDate.toISOString().slice(0, 10))
        .reduce((sum, entry) => sum + entry.hours, 0),
      status: 'Draft', invoiceId, invoiceNumber,
    };
    const invoice: Invoice = {
      id: invoiceId, number: invoiceNumber, projectId, amount: project.budget,
      status: 'Draft', issued: today(), due: invoiceDue, paid: 0,
    };
    setData(value => value.retainerPeriods.some(item => item.projectId === projectId && item.startOn === startOn)
      ? value
      : { ...value, retainerPeriods: [period, ...value.retainerPeriods], invoices: [invoice, ...value.invoices] });
  }, [projectId, user?.accessToken, apiMode]);

  if (!project) return null;
  const currentPeriod = periods.find(period => period.startOn === `${today().slice(0, 7)}-01`);
  const packagePercent = (period: RetainerPeriod) => period.hoursIncluded > 0
    ? Math.round(period.hoursLogged / period.hoursIncluded * 100)
    : null;

  return <div className="retainer-periods-content">
    <Card className="retainer-periods-card">
      <div className="retainer-periods-heading">
        <SectionHeading title="Retainer periods" action={currentPeriod ? <StatusBadge>{currentPeriod.status}</StatusBadge> : undefined} />
        <p>The monthly invoice is created automatically when this tab opens. Review hour usage for each period.</p>
        <div className="retainer-contract-summary"><span>Monthly fee <b>{money(project.budget)}</b></span><span>{project.limit > 0 ? `Package ${hoursText(project.limit)}` : 'No hour package'}</span></div>
      </div>
      {checking && <p className="muted small-text">Checking the invoice for the current period…</p>}
      {periods.length ? <div className="retainer-period-list">{periods.map(period => {
        const percentage = packagePercent(period);
        return <div className="retainer-period-row" key={period.id}>
          <div className="retainer-period-date"><b>{dateText(period.startOn)} — {dateText(period.endOn)}</b><small>{period.startOn.slice(0, 7)}</small></div>
          <div className="retainer-hours"><span>{hoursText(period.hoursLogged)}{period.hoursIncluded > 0 ? ` / ${hoursText(period.hoursIncluded)}` : ''}</span>{percentage !== null && <div className="progress"><i style={{ width: `${Math.min(100, percentage)}%` }} /></div>}<small>{percentage === null ? 'Logged for the period' : `${percentage}% of package used`}</small></div>
          <b className="retainer-period-amount">{money(period.amount)}</b>
          <StatusBadge>{period.status}</StatusBadge>
          {period.invoiceId && <NavLink className="text-button" to="/finance">{period.invoiceNumber} · {t('invoice')}</NavLink>}
        </div>;
      })}</div> : <div className="milestone-empty"><div className="team-banner-icon"><CalendarDays size={20} /></div><div><b>{checking ? 'Creating the current period' : 'No periods yet'}</b><p>Once a period is created, the system generates a draft invoice for the monthly amount.</p></div></div>}
    </Card>
  </div>;
}

function MilestonesTab({ projectId }: { projectId: string }) {
  const { data, setData, user, apiMode, runApi, refresh, money } = useWorkspace();
  const { t } = useI18n();
  const project = data.projects.find(item => item.id === projectId);
  const milestones = data.milestones.filter(item => item.projectId === projectId);
  const [showCreate, setShowCreate] = useState(false);
  const [invoiceMilestone, setInvoiceMilestone] = useState<ProjectMilestone | null>(null);
  if (!project) return null;
  const allocated = milestones.reduce((sum, milestone) => sum + milestone.amount, 0);
  const remaining = Math.max(0, project.budget - allocated);
  const completedAmount = milestones.filter(milestone => milestone.status !== 'Planned').reduce((sum, milestone) => sum + milestone.amount, 0);
  const progress = project.budget > 0 ? Math.min(100, Math.round(completedAmount / project.budget * 100)) : 0;
  const mayManage = !apiMode || user?.role === 'Owner' || user?.role === 'Manager';
  const dueInTwoWeeks = () => new Date(Date.now() + 14 * 86_400_000).toISOString().slice(0, 10);

  const submitMilestone = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const name = String(form.get('name')).trim();
    const amount = Number(form.get('amount'));
    const dueOn = String(form.get('dueOn') ?? '');
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/projects/${projectId}/milestones`, 'POST', {
          name, amountCents: Math.round(amount * 100), dueOn: dueOn || null,
        });
        await refresh();
        setShowCreate(false);
      });
      return;
    }
    setData(value => ({
      ...value,
      milestones: [...value.milestones, {
        id: id(), projectId, name, amount, status: 'Planned', dueOn, invoiceId: '', invoiceNumber: '',
      }],
    }));
    setShowCreate(false);
  };

  const completeMilestone = (milestone: ProjectMilestone) => {
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/projects/${projectId}/milestones/${milestone.id}/complete`, 'PATCH');
        await refresh();
      });
      return;
    }
    setData(value => ({
      ...value,
      milestones: value.milestones.map(item => item.id === milestone.id ? { ...item, status: 'Completed' } : item),
    }));
  };

  const createInvoice = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!invoiceMilestone) return;
    const dueOn = String(new FormData(event.currentTarget).get('dueOn'));
    if (apiMode && user) {
      runApi(async () => {
        await apiRequest(user, `/api/projects/${projectId}/milestones/${invoiceMilestone.id}/invoice`, 'POST', { dueOn });
        await refresh();
        setInvoiceMilestone(null);
      });
      return;
    }
    const nextNo = Math.max(0, ...data.invoices.map(invoice => Number(invoice.number.split('-').pop()) || 0)) + 1;
    const number = `INV-${new Date().getFullYear()}-${String(nextNo).padStart(3, '0')}`;
    const invoiceId = id();
    setData(value => ({
      ...value,
      invoices: [{ id: invoiceId, number, projectId, amount: invoiceMilestone.amount, status: 'Draft', issued: today(), due: dueOn, paid: 0 }, ...value.invoices],
      milestones: value.milestones.map(item => item.id === invoiceMilestone.id
        ? { ...item, status: 'Invoiced', invoiceId, invoiceNumber: number }
        : item),
    }));
    setInvoiceMilestone(null);
  };

  return <div className="milestones-content">
    <Card className="milestones-card">
      <div className="milestones-heading"><SectionHeading title="Payment milestones" action={mayManage && remaining > 0 ? <Button icon={Plus} onClick={() => setShowCreate(true)}>{t('Add milestone')}</Button> : undefined} />
        <div className="milestone-budget"><span>Allocated <b>{money(allocated)}</b> of {money(project.budget)}</span><span>{money(remaining)} left</span></div>
        <div className="progress"><i style={{ width: `${project.budget ? Math.min(100, allocated / project.budget * 100) : 0}%` }} /></div>
        <small className="milestone-progress-copy">{t('{n} of {m} milestones completed', { n: milestones.filter(item => item.status !== 'Planned').length, m: milestones.length })} · {progress}% of budget</small>
      </div>
      {milestones.length ? <div className="milestone-list">{milestones.map(milestone => <div className="milestone-row" key={milestone.id}>
        <div className={`milestone-mark ${milestone.status === 'Planned' ? '' : 'complete'}`}>{milestone.status === 'Planned' ? <Clock3 size={15} /> : <Check size={15} />}</div>
        <div className="milestone-details"><b>{milestone.name}</b><small>{milestone.dueOn ? `Due ${dateText(milestone.dueOn)}` : 'No deadline'}</small></div>
        <b className="milestone-amount">{money(milestone.amount)}</b>
        <StatusBadge>{milestone.status}</StatusBadge>
        {mayManage && milestone.status === 'Planned' && <Button variant="secondary" onClick={() => completeMilestone(milestone)}>{t('Mark as completed')}</Button>}
        {mayManage && milestone.status === 'Completed' && <Button onClick={() => setInvoiceMilestone(milestone)} icon={CircleDollarSign}>{t('Create invoice')}</Button>}
        {(milestone.status === 'Invoiced' || milestone.status === 'Paid') && <span className="milestone-invoice">{milestone.invoiceNumber}{milestone.invoiceId && <NavLink to="/finance"> · {t('view')}</NavLink>}</span>}
      </div>)}</div> : <div className="milestone-empty"><div className="team-banner-icon"><CircleDollarSign size={20} /></div><div><b>Add the first milestone</b><p>Split the budget into separate payments, for example a deposit and a post-delivery payment.</p></div></div>}
    </Card>
    {showCreate && <Modal title="New payment milestone" subtitle={`Remaining budget: ${money(remaining)}.`} onClose={() => setShowCreate(false)}><form className="form-grid" onSubmit={submitMilestone}>
      <label className="full">{t('Milestone name')}<input name="name" maxLength={160} required placeholder={t('e.g. project deposit')} /></label>
      <label>{t('Amount, $')}<input name="amount" type="number" min="0.01" max={remaining} step="0.01" required /></label>
      <label>{t('Due date')}<input name="dueOn" type="date" /></label>
      <div className="modal-actions"><Button variant="secondary" onClick={() => setShowCreate(false)}>{t('Cancel')}</Button><Button type="submit">{t('Add milestone')}</Button></div>
    </form></Modal>}
    {invoiceMilestone && <Modal title={t('Invoice for milestone "{name}"', { name: invoiceMilestone.name })} subtitle={t('Invoice amount: {amount}.', { amount: money(invoiceMilestone.amount) })} onClose={() => setInvoiceMilestone(null)}><form className="form-grid" onSubmit={createInvoice}>
      <label className="full">{t('Due date')}<input name="dueOn" type="date" defaultValue={dueInTwoWeeks()} required /></label>
      <div className="modal-actions"><Button variant="secondary" onClick={() => setInvoiceMilestone(null)}>{t('Cancel')}</Button><Button type="submit">{t('Create draft')}</Button></div>
    </form></Modal>}
  </div>;
}

function ProjectTeamTab({ projectId, assignments, entries }: { projectId: string; assignments: ProjectAssignment[]; entries: WorkspaceData['entries'] }) {
  const { data, user, apiMode, runApi, refresh, money } = useWorkspace();
  const { t } = useI18n();
  const members = data.team.filter(member => member.role === 'Executor');
  const [selectedMemberId, setSelectedMemberId] = useState('');
  const [costRateInput, setCostRateInput] = useState('');
  const [clientRateInput, setClientRateInput] = useState('');
  const firstMemberId = members.find(member => !assignments.some(assignment => assignment.userId === member.id))?.id
    ?? members[0]?.id ?? '';
  const memberId = members.some(member => member.id === selectedMemberId) ? selectedMemberId : firstMemberId;
  const selectedAssignment = assignments.find(assignment => assignment.userId === memberId);
  const costRate = costRateInput || String(selectedAssignment?.costRate ?? 0);
  const clientRate = clientRateInput || String(selectedAssignment?.clientRate ?? 0);
  const mayAssign = apiMode && !!user && user.role !== 'Executor';

  const submitAssignment = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!user || !memberId) return;
    runApi(async () => {
      await apiRequest(user, `/api/projects/${projectId}/members`, 'POST', {
        userId: memberId,
        costRateCents: Math.round(Number(costRate) * 100),
        clientRateCents: Math.round(Number(clientRate) * 100),
      });
      await refresh();
    });
  };

  return <div className="project-team-content">
    <Card className="project-team-card">
      <SectionHeading title="Assigned members" action={<span className="count-pill">{assignments.length}</span>} />
      {assignments.length ? <div className="project-team-list">{assignments.map(assignment => {
        const hours = entries.filter(entry => entry.userId === assignment.userId).reduce((sum, entry) => sum + entry.hours, 0);
        return <div className="project-team-row" key={assignment.userId}>
          <div className="project-team-person"><Avatar name={assignment.displayName} color="green" small /><span><b>{assignment.displayName}</b><small>{assignment.role === 'Executor' ? 'Executor' : assignment.role}</small></span></div>
          <span>{hoursText(hours)}<small>on project</small></span>
          <span>{money(assignment.clientRate)}<small>client rate / hr</small></span>
          <span>{money(assignment.costRate)}<small>cost / hr</small></span>
        </div>;
      })}</div> : <div className="project-team-empty"><b>No members assigned yet</b><p>Add an executor to the project to track their hours and margin.</p></div>}
      {mayAssign && members.length > 0 && <form className="project-assignment-form" onSubmit={submitAssignment}>
        <label>{t('Executor')}<select value={memberId} onChange={event => {
          setSelectedMemberId(event.target.value);
          const assignment = assignments.find(item => item.userId === event.target.value);
          setCostRateInput(String(assignment?.costRate ?? 0));
          setClientRateInput(String(assignment?.clientRate ?? 0));
        }}>{members.map(member => <option key={member.id} value={member.id}>{member.displayName}{assignments.some(assignment => assignment.userId === member.id) ? ' · assigned' : ''}</option>)}</select></label>
        <label>{t('Cost rate, $/hr')}<input type="number" min="0" step="0.01" value={costRate} onChange={event => setCostRateInput(event.target.value)} required /></label>
        <label>{t('Client rate, $/hr')}<input type="number" min="0" step="0.01" value={clientRate} onChange={event => setClientRateInput(event.target.value)} required /></label>
        <Button type="submit" icon={Plus}>{selectedAssignment ? t('Save rates') : t('Assign executor')}</Button>
      </form>}
      {mayAssign && members.length === 0 && <div className="project-team-empty"><p>Invite an executor to the workspace first.</p><NavLink className="text-button" to="/team">{t('Go to team')} <ArrowRight size={13} /></NavLink></div>}
      {!apiMode && <div className="project-team-empty"><p>Member assignment is available in an account with API enabled.</p></div>}
    </Card>
    <p className="project-team-note">Member margin is estimated as the difference between the client rate and cost, multiplied by their logged hours.</p>
  </div>;
}

function Team() {
  const { data, setData, user, apiMode, runApi, refresh } = useWorkspace();
  const { t } = useI18n();
  const [sent, setSent] = useState(false);
  const [inviteToken, setInviteToken] = useState('');
  const [editingMember, setEditingMember] = useState<TeamMember | null>(null);
  const [memberBusy, setMemberBusy] = useState(false);
  const [memberError, setMemberError] = useState('');
  const [openMemberMenuId, setOpenMemberMenuId] = useState<string | null>(null);
  const mayInvite = !apiMode || user?.role === 'Owner';
  const mayManageMembers = apiMode && user?.role === 'Owner';
  useEffect(() => {
    if (!apiMode || !user) return;
    let active = true;
    listTeamMembers(user).then(team => {
      if (active) {
        setData(current => ({
          ...current,
          team,
          projectAssignments: current.projectAssignments.filter(assignment => team.some(member => member.id === assignment.userId)),
        }));
      }
    }).catch(error => {
      if (active) setMemberError(error instanceof Error ? error.message : 'Could not refresh the member list.');
    });
    return () => { active = false; };
  }, [apiMode, user?.accessToken]);
  const submitInvite = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    if (!apiMode || !user) { setSent(true); return; }
    const email = String(form.get('email'));
    const role = String(form.get('role'));
    runApi(async () => {
      const invitation = await apiRequest<{ token: string }>(user, '/api/team/invitations', 'POST', { email, role: role === 'Manager' ? 'Manager' : 'Executor' });
      await refresh();
      setInviteToken(invitation.token);
      setSent(true);
    });
  };
  const updateMember = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!user || !editingMember) return;
    const form = new FormData(event.currentTarget);
    const login = String(form.get('login') ?? '').trim();
    const password = String(form.get('password') ?? '');
    setMemberBusy(true);
    setMemberError('');
    try {
      await apiRequest<void>(user, `/api/team/${encodeURIComponent(editingMember.id)}`, 'PATCH', { login, password: password || null });
      await refresh();
      setEditingMember(null);
    } catch (error) {
      setMemberError(error instanceof Error ? error.message : 'Could not update the member.');
    } finally {
      setMemberBusy(false);
    }
  };
  const removeMember = async (member: TeamMember) => {
    setOpenMemberMenuId(null);
    if (!user || !window.confirm(t('Remove access for member "{name}"? They will be removed from the team and projects, but time entries are kept.', { name: member.displayName }))) return;
    setMemberBusy(true);
    setMemberError('');
    try {
      await apiRequest<void>(user, `/api/team/${encodeURIComponent(member.id)}`, 'DELETE');
      const team = await listTeamMembers(user);
      setData(current => ({
        ...current,
        team,
        projectAssignments: current.projectAssignments.filter(assignment => team.some(item => item.id === assignment.userId)),
      }));
    } catch (error) {
      if (error instanceof ApiError && error.status === 404) {
        try {
          const team = await listTeamMembers(user);
          setData(current => ({
            ...current,
            team,
            projectAssignments: current.projectAssignments.filter(assignment => team.some(item => item.id === assignment.userId)),
          }));
          if (!team.some(item => item.id === member.id)) return;
          setMemberError('The server returned 404, but the member is still in the list. Restart the API and refresh the page.');
          return;
        } catch (refreshError) {
          setMemberError(refreshError instanceof Error ? refreshError.message : 'Could not refresh the member list.');
          return;
        }
      }
      setMemberError(error instanceof Error ? error.message : 'Could not remove the member.');
    } finally {
      setMemberBusy(false);
    }
  };
  const solo = data.team.length <= 1;
  return <div className="page-content"><PageTitle eyebrow="WORKSPACE" title="Team" description="Work solo or invite your team." actions={mayInvite ? <Button icon={Plus} onClick={() => { setSent(false); setInviteToken(''); document.getElementById('invite-email')?.focus(); }}>{t('Invite member')}</Button> : undefined} />
    <Card className="team-banner"><div className="team-banner-icon"><Users size={24} /></div><div><h2>{solo ? t('SOLO MODE') : t('TEAM WORKSPACE')}</h2><p>{solo ? t('RIGHT NOW THE WORKSPACE ONLY HAS YOU. ADD MEMBERS WHEN YOU ARE READY TO COLLABORATE.') : t('TEAM MEMBERS WORK IN A SHARED SPACE WITH ACCESS BASED ON THEIR ROLE.')}</p></div><span className="solo-pill"><i /> {solo ? 'Active' : `${data.team.length} members`}</span></Card>
    {memberError && !editingMember && <div className="api-error" role="alert">{memberError}</div>}
    <Card className="team-card">
      <SectionHeading title="Workspace members" action={<span className="count-pill">{t('{n} members', { n: data.team.length })}</span>} />
      {data.team.map(member => {
        const canManageMember = mayManageMembers && member.role !== 'Owner';
        const menuOpen = openMemberMenuId === member.id;
        return <div className="team-row" key={member.id}>
          <div className="client-cell"><div className="avatar">{member.displayName.slice(0, 1).toUpperCase()}</div><div><b>{member.id === user?.userId ? 'You' : member.displayName}</b><small>{member.login}{member.email ? ` · ${member.email}` : ''}</small></div></div>
          <StatusBadge>{member.role === 'Owner' ? 'Owner' : member.role === 'Manager' ? 'Manager' : 'Executor'}</StatusBadge>
          
          <span className="team-hours">{hoursText(data.entries.filter(entry => entry.userId === member.id).reduce((sum, entry) => sum + entry.hours, 0))} <small>{t('all time')}</small></span>
          <div className="team-actions">
            {canManageMember && <>
              <button type="button" className="icon-btn" aria-label={t('Actions for {name}', { name: member.displayName })} aria-haspopup="menu" aria-expanded={menuOpen} onClick={() => setOpenMemberMenuId(menuOpen ? null : member.id)} disabled={memberBusy}><MoreHorizontal size={18} /></button>
              {menuOpen && <div className="team-action-menu" role="menu">
                <button type="button" role="menuitem" onClick={() => { setOpenMemberMenuId(null); setMemberError(''); setEditingMember(member); }}><Pencil size={14} />{t('Edit')}</button>
                <button type="button" role="menuitem" className="danger" onClick={() => void removeMember(member)}><Trash2 size={14} />{t('Delete')}</button>
              </div>}
            </>}
          </div>
        </div>;
      })}
    </Card>
    {mayInvite && <Card className="invite-card"><div><h3>{t('READY TO WORK TOGETHER?')}</h3><p>{t('INVITE A MANAGER OR AN EXECUTOR. ACCESS TO PROJECTS AND AMOUNTS IS DETERMINED BY THE ROLE.')}</p></div><form className="invite-form" onSubmit={submitInvite}><input id="invite-email" name="email" type="email" required placeholder="Member email" /><select name="role" aria-label="Member role"><option>{t('Executor')}</option><option>{t('Manager')}</option></select><Button type="submit" icon={Send}>{t('Send invitation')}</Button></form>{sent && <p className="success-message"><Check size={15} /> {apiMode ? 'Invitation created. Copy the token and pass it to the member:' : 'Invitation prepared for sending.'}</p>}{inviteToken && <div className="invite-token"><code>{inviteToken}</code></div>}</Card>}
    <div className="team-permissions"><div><h3>{t('ROLES AND ACCESS')}</h3><p>{t('PROTECT FINANCIAL INFORMATION BY GIVING EVERYONE ONLY THE ACCESS LEVEL THEY NEED.')}</p></div><Card><b>{t('Owner')}</b><p>{t('Full access to projects, clients, invoices and settings.')}</p></Card><Card><b>{t('Manager')}</b><p>{t('Manages clients, projects, invoices and members.')}</p></Card><Card><b>{t('Executor')}</b><p>{t('Works only with assigned projects, time and chats.')}</p></Card></div>
    {editingMember && <Modal title="Edit member" subtitle={`Change the login or set a new password for ${editingMember.displayName}.`} onClose={() => { if (!memberBusy) setEditingMember(null); }}><form className="form-grid" onSubmit={updateMember}><label className="full">{t('Login')}<input name="login" defaultValue={editingMember.login} maxLength={256} autoComplete="username" required /></label><label className="full">{t('New password')}<input name="password" type="password" autoComplete="new-password" minLength={12} placeholder={t('Leave empty to keep unchanged')} /></label><p className="team-password-hint">If you set a password, it needs at least 12 characters, upper and lower case letters, a digit and a special character.</p>{memberError && <p className="error-text full" role="alert">{memberError}</p>}<div className="modal-actions"><Button variant="secondary" disabled={memberBusy} onClick={() => setEditingMember(null)}>{t('Cancel')}</Button><Button type="submit" disabled={memberBusy}>{memberBusy ? t('Saving…') : t('Save')}</Button></div></form></Modal>}
  </div>;
}

function Chats() {
  const { data, setData, apiMode, user, runApi, refresh } = useWorkspace();
  const { t } = useI18n();
  const [selected, setSelected] = useState(data.projects[0]?.id ?? '');
  const [chatMode, setChatMode] = useState<'inbox' | 'projects'>('inbox');
  const [message, setMessage] = useState('');
  const [botStatus, setBotStatus] = useState<TelegramBotStatus | null>(null);
  const [projectTelegramStatus, setProjectTelegramStatus] = useState<ProjectTelegramStatus | null>(null);
  const [botToken, setBotToken] = useState('');
  const [connectLink, setConnectLink] = useState<{ projectId: string; startUrl: string; expiresAt: string } | null>(null);
  const [telegramError, setTelegramError] = useState('');
  const [telegramNotice, setTelegramNotice] = useState('');
  const [telegramBusy, setTelegramBusy] = useState(false);
  const project = data.projects.find(item => item.id === selected);
  const canManageTelegram = user?.role === 'Owner' || user?.role === 'Manager';
  const telegramStartUrl = botStatus?.botUsername
    ? `https://t.me/${botStatus.botUsername}?start=register`
    : null;

  useEffect(() => {
    if (!data.projects.some(item => item.id === selected))
      setSelected(data.projects[0]?.id ?? '');
  }, [data.projects, selected]);

  useEffect(() => {
    if (!apiMode || !user) {
      setBotStatus(null);
      setProjectTelegramStatus(null);
      return;
    }

    let active = true;
    setProjectTelegramStatus(null);
    setConnectLink(null);
    const loadTelegramStatus = async () => {
      try {
        const [bot, projectStatus] = await Promise.all([
          getTelegramBotStatus(user),
          selected ? getProjectTelegramStatus(user, selected) : Promise.resolve(null),
        ]);
        if (!active) return;
        setBotStatus(bot);
        setProjectTelegramStatus(projectStatus);
        setTelegramError('');
        if (projectStatus?.isLinked) setConnectLink(null);
      } catch (error) {
        if (active) setTelegramError(error instanceof Error ? error.message : 'Could not check the Telegram connection.');
      }
    };

    void loadTelegramStatus();
    const interval = window.setInterval(() => void loadTelegramStatus(), 5000);
    return () => {
      active = false;
      window.clearInterval(interval);
    };
  }, [apiMode, selected, user?.accessToken]);

  const saveTelegramBot = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!user || !botToken.trim()) return;
    setTelegramBusy(true);
    setTelegramError('');
    setTelegramNotice('');
    try {
      setBotStatus(await configureTelegramBot(user, botToken.trim()));
      setBotToken('');
      setTelegramNotice('Telegram bot connected to the workspace.');
    } catch (error) {
      setTelegramError(error instanceof Error ? error.message : 'Could not connect the Telegram bot.');
    } finally {
      setTelegramBusy(false);
    }
  };

  const disconnectTelegramBot = async () => {
    if (!user || !window.confirm(t('Disconnect the Telegram bot from this workspace?'))) return;
    setTelegramBusy(true);
    setTelegramError('');
    setTelegramNotice('');
    try {
      await removeTelegramBot(user);
      setBotStatus({ isConfigured: false, botUsername: null });
      setProjectTelegramStatus(null);
      setConnectLink(null);
      setTelegramNotice('Telegram bot disconnected.');
    } catch (error) {
      setTelegramError(error instanceof Error ? error.message : 'Could not disconnect the Telegram bot.');
    } finally {
      setTelegramBusy(false);
    }
  };

  const createTelegramLink = async () => {
    if (!user || !project) return;
    setTelegramBusy(true);
    setTelegramError('');
    setTelegramNotice('');
    try {
      const link = await createProjectTelegramLink(user, project.id);
      setConnectLink({ projectId: project.id, ...link });
    } catch (error) {
      setTelegramError(error instanceof Error ? error.message : 'Could not create a Telegram link.');
    } finally {
      setTelegramBusy(false);
    }
  };

  const disconnectProjectTelegram = async () => {
    if (!user || !project || !window.confirm(t('Disconnect the Telegram client from this project?'))) return;
    setTelegramBusy(true);
    setTelegramError('');
    try {
      await removeProjectTelegramLink(user, project.id);
      setProjectTelegramStatus(status => status ? { ...status, isLinked: false, linkedAt: null } : status);
      setTelegramNotice('Telegram disconnected from the project.');
    } catch (error) {
      setTelegramError(error instanceof Error ? error.message : 'Could not disconnect Telegram from the project.');
    } finally {
      setTelegramBusy(false);
    }
  };

  const copyTelegramLink = async () => {
    if (!connectLink) return;
    try {
      await navigator.clipboard.writeText(connectLink.startUrl);
      setTelegramNotice('Link copied. Send it to the client.');
      setTelegramError('');
    } catch {
      setTelegramError('Could not copy the link. Copy it manually.');
    }
  };

  const copyPublicTelegramLink = async () => {
    if (!telegramStartUrl) return;
    try {
      await navigator.clipboard.writeText(telegramStartUrl);
      setTelegramNotice('Client registration link copied.');
      setTelegramError('');
    } catch {
      setTelegramError('Could not copy the link. Copy it manually.');
    }
  };

  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!message.trim()) return;
    if (apiMode && user) {
      const text = message.trim();
      runApi(async () => {
        await apiRequest(user, `/api/projects/${selected}/messages`, 'POST', { message: text });
        await refresh();
        setMessage('');
      });
      return;
    }
    setData(value => ({ ...value, messages: [...value.messages, { id: id(), projectId: selected, author: 'Roman', message: message.trim(), time: new Date().toLocaleTimeString(getLocale(), { hour: '2-digit', minute: '2-digit' }) }] }));
    setMessage('');
  };
  const telegramBlocked = apiMode && botStatus?.isConfigured && !projectTelegramStatus?.isLinked;

  return <div className="page-content">
    <PageTitle eyebrow="WORKSPACE" title="Chats" description="Client inboxes from Telegram and project discussions." />
    {apiMode && user && <Card className="invite-card telegram-card">
      <div>
        <h3>{t('TELEGRAM FOR YOUR WORKSPACE')}</h3>
<p>{botStatus?.isConfigured
          ? `Connected bot @${botStatus.botUsername}. The client registers by sharing their name and phone number, then can message the CRM.`
          : t('CONNECT A TELEGRAM BOT SO CLIENTS CAN REGISTER AND OPEN CONVERSATIONS IN THE CRM INBOX.')}
        </p>
<p>{botStatus?.isConfigured
          ? 'The bot must not have an active webhook. The token is stored securely on the server.'
          : t('IN DEMO MODE MESSAGES ARE STORED ONLY IN THIS BROWSER. SIGN IN VIA API TO SET UP A BOT.')}
        </p>
      </div>
      {user.role === 'Owner'
        ? <form className="telegram-token-form" onSubmit={saveTelegramBot}>
          <input
            type="password"
            autoComplete="new-password"
            placeholder={t('BotFather token')}
            aria-label={t('Telegram bot token')}
            value={botToken}
            onChange={event => setBotToken(event.target.value)}
            required
          />
          <Button type="submit" disabled={telegramBusy}>{telegramBusy ? t('Checking…') : botStatus?.isConfigured ? t('Update bot') : t('Connect bot')}</Button>
          {botStatus?.isConfigured && <Button type="button" variant="secondary" disabled={telegramBusy} onClick={() => void disconnectTelegramBot()}>{t('Disconnect')}</Button>}
        </form>
        : <p>{botStatus?.isConfigured ? 'Clients can register via the link above; a conversation appears after the first message.' : 'Ask the workspace owner to configure the bot.'}</p>}
      {canManageTelegram && telegramStartUrl && <div className="telegram-start-link">
        <a href={telegramStartUrl} target="_blank" rel="noreferrer">{telegramStartUrl}</a>
        <button type="button" className="text-button" onClick={() => void copyPublicTelegramLink()}>{t('Copy link for the client')}</button>
        <small>The client opens the link, sends their name, shares their contact and messages after registering.</small>
      </div>}
      {telegramError && <p className="telegram-feedback error-text" role="alert">{telegramError}</p>}
      {telegramNotice && <p className="telegram-feedback success-message">{telegramNotice}</p>}
    </Card>}
    {!apiMode && <Card className="invite-card telegram-card"><div><h3>{t('TELEGRAM IS UNAVAILABLE IN DEMO MODE')}</h3><p>{t('IN DEMO MODE MESSAGES ARE STORED ONLY IN THIS BROWSER. SIGN IN VIA API TO SET UP A BOT.')}</p></div></Card>}
    {apiMode && canManageTelegram && <div className="chat-view-switch" aria-label="Chat type">
      <button type="button" className={chatMode === 'inbox' ? 'active' : ''} aria-pressed={chatMode === 'inbox'} onClick={() => setChatMode('inbox')}>{t('Client inbox')}</button>
      <button type="button" className={chatMode === 'projects' ? 'active' : ''} aria-pressed={chatMode === 'projects'} onClick={() => setChatMode('projects')}>{t('Project chats')}</button>
    </div>}
    {apiMode && canManageTelegram && user && chatMode === 'inbox'
      ? <TelegramInbox user={user} botConfigured={Boolean(botStatus?.isConfigured)} />
      : <Card className="chat-layout">
      <aside className="chat-sidebar">
        <div className="chat-sidebar-heading"><b>Messages</b><button className="icon-btn" aria-label={t('New message')}><Plus size={17} /></button></div>
        <div className="search-field"><Search size={15} /><input placeholder={t('Search chats...')} /></div>
        {data.projects.map(item => <button className={`chat-project ${selected === item.id ? 'selected' : ''}`} key={item.id} onClick={() => setSelected(item.id)}>
          <Avatar name={item.name} color={item.color} />
          <span><b>{item.name}</b><small>{clientName(data.clients, item.clientId)}</small></span>
          {data.messages.some(msg => msg.projectId === item.id) && <i />}
        </button>)}
      </aside>
      <div className="chat-window">
        {project ? <>
          <div className="chat-window-head">
            <Avatar name={project.name} color={project.color} />
            <div><b>{project.name}</b><small>{clientName(data.clients, project.clientId)} · {t('Project chat')}</small></div>
            <button className="icon-btn" aria-label={t('Chat settings')}><MoreHorizontal size={18} /></button>
          </div>
          {apiMode && user && <div className="telegram-project-status">
            {!botStatus?.isConfigured
              ? <span>The Telegram bot is not configured yet; messages will stay in the CRM only.</span>
              : projectTelegramStatus?.isLinked
                ? <><span>Telegram is connected to this project.</span>{canManageTelegram && <button type="button" className="text-button" disabled={telegramBusy} onClick={() => void disconnectProjectTelegram()}>{t('Disconnect')}</button>}</>
                : canManageTelegram
                  ? <><span>Connect the client to send and receive messages via Telegram.</span><button type="button" className="text-button" disabled={telegramBusy || !projectTelegramStatus} onClick={() => void createTelegramLink()}>{telegramBusy ? t('Creating…') : t('Create link')}</button></>
                  : <span>Waiting for the owner or manager to connect the Telegram client.</span>}
            {connectLink?.projectId === project.id && <div className="telegram-start-link">
              <a href={connectLink.startUrl} target="_blank" rel="noreferrer">{connectLink.startUrl}</a>
              <button type="button" className="text-button" onClick={() => void copyTelegramLink()}>{t('Copy link')}</button>
              <small>The link is valid for 30 minutes. Send it to the client; they must press Start in Telegram.</small>
            </div>}
            {projectTelegramStatus?.isLinked && <small>If one Telegram chat is linked to several projects, replies go to the project with the latest activity.</small>}
          </div>}
          <div className="chat-messages">{data.messages.filter(msg => msg.projectId === project.id).map(msg => {
            const own = msg.author === (apiMode && user ? authDisplayName(user) : 'Roman');
            return <div className={`chat-message ${own ? 'own-message' : ''}`} key={msg.id}>
              <Avatar name={msg.author} color={own ? 'dark' : project.color} small />
              <div><div className="chat-author"><b>{msg.author}</b><small>{msg.time}</small></div><p>{msg.message}</p></div>
            </div>;
          })}</div>
          <form className="chat-form" onSubmit={submit}>
            <input value={message} onChange={event => setMessage(event.target.value)} placeholder={telegramBlocked ? 'Connect the client in Telegram first' : t('Type a message...')} disabled={telegramBlocked} />
            <button className="send-button" aria-label={t('Send')} disabled={telegramBlocked}><Send size={16} /></button>
          </form>
        </> : <div className="empty-state">Select a project to open a chat.</div>}
      </div>
    </Card>}
  </div>;
}

function TelegramInbox({ user, botConfigured }: { user: AuthUser; botConfigured: boolean }) {
  const [conversations, setConversations] = useState<TelegramConversation[]>([]);
  const [selectedId, setSelectedId] = useState('');
  const [messages, setMessages] = useState<TelegramConversationMessage[]>([]);
  const [message, setMessage] = useState('');
  const [query, setQuery] = useState('');
  const [label, setLabel] = useState('');
  const [editingLabel, setEditingLabel] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [emojiOpen, setEmojiOpen] = useState(false);
  const selected = conversations.find(item => item.id === selectedId);
  const filteredConversations = conversations.filter(item =>
    `${item.title} ${item.clientName} ${item.phoneNumber ?? ''}`.toLowerCase().includes(query.toLowerCase()));

  const deleteConversation = async () => {
    if (!selected || !window.confirm('Видалити цей чат і всю історію повідомлень безповоротно?')) return;
    setBusy(true);
    setError('');
    try {
      await deleteTelegramConversation(user, selected.id);
      setConversations(await listTelegramConversations(user));
      setSelectedId('');
      setMessages([]);
    } catch (deleteError) {
      setError(deleteError instanceof Error ? deleteError.message : 'Не вдалося видалити чат.');
    } finally {
      setBusy(false);
    }
  };

  const clearHistory = async () => {
    if (!selected) return;
    if (!window.confirm('Очистити всю історію повідомлень у цьому чаті?')) return;
    setBusy(true);
    setError('');
    try {
      await clearTelegramConversationHistory(user, selected.id);
      setMessages([]);
      setConversations(await listTelegramConversations(user));
    } catch (clearError) {
      setError(clearError instanceof Error ? clearError.message : 'Не вдалося очистити історію.');
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => {
    let active = true;
    const load = async () => {
      try {
        const items = await listTelegramConversations(user);
        if (!active) return;
        setConversations(items);
        setSelectedId(current => items.some(item => item.id === current) ? current : items[0]?.id ?? '');
        setError('');
      } catch (loadError) {
        if (active) setError(loadError instanceof Error ? loadError.message : 'Не вдалося завантажити чати.');
      }
    };
    void load();
    const interval = window.setInterval(() => void load(), 5000);
    return () => {
      active = false;
      window.clearInterval(interval);
    };
  }, [user.accessToken]);

  useEffect(() => {
    if (!selectedId) {
      setMessages([]);
      return;
    }
    setMessages([]);
    let active = true;
    const load = async () => {
      try {
        const items = await listTelegramConversationMessages(user, selectedId);
        if (active) setMessages(items);
      } catch (loadError) {
        if (active) setError(loadError instanceof Error ? loadError.message : 'Не вдалося завантажити повідомлення.');
      }
    };
    void load();
    const interval = window.setInterval(() => void load(), 4000);
    return () => {
      active = false;
      window.clearInterval(interval);
    };
  }, [selectedId, user.accessToken]);

  useEffect(() => {
    setLabel(selected?.label ?? '');
    setEditingLabel(false);
  }, [selectedId, selected?.label]);

  const send = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!selected || !message.trim()) return;
    setBusy(true);
    setError('');
    try {
      await sendTelegramConversationMessage(user, selected.id, message.trim());
      setMessage('');
      setMessages(await listTelegramConversationMessages(user, selected.id));
      setConversations(await listTelegramConversations(user));
    } catch (sendError) {
      setError(sendError instanceof Error ? sendError.message : 'Не вдалося надіслати повідомлення.');
    } finally {
      setBusy(false);
    }
  };

  const sendAttachment = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!selected || !selectedFile) return;
    setBusy(true);
    setError('');
    try {
      await sendTelegramConversationMedia(user, selected.id, selectedFile, message.trim() || undefined);
      setSelectedFile(null);
      setMessage('');
      setMessages(await listTelegramConversationMessages(user, selected.id));
      setConversations(await listTelegramConversations(user));
    } catch (sendError) {
      setError(sendError instanceof Error ? sendError.message : 'Не вдалося надіслати вкладення.');
    } finally {
      setBusy(false);
    }
  };

  const saveLabel = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!selected) return;
    setBusy(true);
    setError('');
    try {
      await setTelegramConversationLabel(user, selected.id, label.trim() || null);
      setConversations(await listTelegramConversations(user));
      setEditingLabel(false);
    } catch (saveError) {
      setError(saveError instanceof Error ? saveError.message : 'Не вдалося зберегти підпис.');
    } finally {
      setBusy(false);
    }
  };

  return <Card className="chat-layout telegram-inbox">
    <aside className="chat-sidebar">
      <div className="chat-sidebar-heading"><b>Клієнтські чати</b><span>{conversations.length}</span></div>
      <div className="search-field"><Search size={15} /><input placeholder="Пошук чату..." aria-label="Пошук клієнтських чатів" value={query} onChange={event => setQuery(event.target.value)} /></div>
      {filteredConversations.map(item => <button
        type="button"
        className={`chat-project ${selectedId === item.id ? 'selected' : ''}`}
        key={item.id}
        onClick={() => setSelectedId(item.id)}
      >
        <Avatar name={item.title} color="blue" />
        <span><b>{item.title}</b><small>{item.lastMessage ?? item.clientName}</small></span>
        <i />
      </button>)}
      {!filteredConversations.length && <p className="inbox-empty-list">{conversations.length ? 'За цим запитом чатів не знайдено.' : 'Після реєстрації та першого повідомлення клієнта тут з’явиться чат.'}</p>}
    </aside>
    <div className="chat-window">
      {selected ? <>
        <div className="chat-window-head">
          <Avatar name={selected.title} color="blue" />
          <div><b>{selected.title}</b><small>{selected.clientName}{selected.phoneNumber ? ` · ${selected.phoneNumber}` : ''}</small></div>
          <button type="button" className="text-button" onClick={() => setEditingLabel(value => !value)}>
            {editingLabel ? 'Скасувати' : selected.label ? 'Змінити підпис' : 'Додати підпис'}
          </button>
          {!busy && <>
            <button type="button" className="text-button" onClick={() => void clearHistory()}>Очистити історію</button>
            <button type="button" className="text-button danger" onClick={() => void deleteConversation()}><Trash2 size={13} />Видалити чат</button>
          </>}
        </div>
        {editingLabel && <form className="chat-label-form" onSubmit={saveLabel}>
          <input value={label} maxLength={80} onChange={event => setLabel(event.target.value)} placeholder="Власний підпис (необов’язково)" aria-label="Підпис чату" />
          <button type="submit" className="text-button" disabled={busy}>Зберегти</button>
          {selected.label && <button type="button" className="text-button" disabled={busy} onClick={() => setLabel('')}>Очистити поле</button>}
        </form>}
        <div className="chat-messages">
          {messages.map(item => <div className={`chat-message ${item.isFromClient ? '' : 'own-message'}`} key={item.id}>
            <Avatar name={item.authorName} color={item.isFromClient ? 'blue' : 'dark'} small />
            <div>
              <div className="chat-author"><b>{item.authorName}</b><small>{new Date(item.createdAt).toLocaleString('uk-UA')}</small></div>
              {item.messageType === 'photo' && item.fileName && (
                <button type="button" className="chat-media chat-photo" onClick={() => void downloadTelegramConversationMedia(user, selected.id, item.id, item.fileName)}>
                  <ArrowDownToLine size={16} /> Зображення: {item.fileName}
                </button>
              )}
              {item.messageType === 'voice' && item.fileName && (
                <button type="button" className="chat-media" onClick={() => void downloadTelegramConversationMedia(user, selected.id, item.id, item.fileName)}>
                  <ArrowDownToLine size={16} /> Голосове повідомлення: {item.fileName}
                </button>
              )}
              {item.messageType === 'document' && item.fileName && (
                <button type="button" className="chat-media" onClick={() => void downloadTelegramConversationMedia(user, selected.id, item.id, item.fileName)}>
                  <ArrowDownToLine size={16} /> Файл: {item.fileName}{item.fileSize ? ` · ${Math.ceil(item.fileSize / 1024)} КБ` : ''}
                </button>
              )}
              {item.caption && <p>{item.caption}</p>}
              {item.messageType === 'text' && <p>{item.text}</p>}
            </div>
          </div>)}
        </div>
        {selectedFile && <div className="chat-selected-file"><Paperclip size={15} /><span>{selectedFile.name}</span><button type="button" onClick={() => setSelectedFile(null)} aria-label="Видалити вкладення"><X size={14} /></button></div>}
        {emojiOpen && <div className="chat-emoji-picker" aria-label="Емодзі">
          {['😀','👍','❤️','😊','🙌','🎉','✅','🔥','👋','🙏'].map(emoji => <button type="button" key={emoji} onClick={() => { setMessage(value => `${value}${emoji}`); setEmojiOpen(false); }}>{emoji}</button>)}
        </div>}
        <form className="chat-form" onSubmit={selectedFile ? sendAttachment : send}>
          <label className="chat-tool-button" aria-label="Додати вкладення">
            <Paperclip size={17} />
            <input type="file" accept="image/*,audio/*,.pdf,.doc,.docx,.xls,.xlsx,.txt,.zip" hidden onChange={event => setSelectedFile(event.target.files?.[0] ?? null)} />
          </label>
          <button type="button" className="chat-tool-button" aria-label="Додати емодзі" onClick={() => setEmojiOpen(value => !value)}><Smile size={17} /></button>
          <input value={message} maxLength={4000} onChange={event => setMessage(event.target.value)} placeholder={botConfigured ? 'Напишіть клієнту...' : 'Спочатку налаштуйте Telegram-бота'} disabled={!botConfigured || busy} />
          <button type="submit" className="send-button" aria-label="Надіслати" disabled={!botConfigured || busy || (!message.trim() && !selectedFile)}><Send size={16} /></button>
        </form>
      </> : <div className="empty-state">{botConfigured ? 'Оберіть чат або зачекайте на перше повідомлення клієнта.' : 'Налаштуйте Telegram-бота, щоб приймати повідомлення.'}</div>}
      {error && <p className="telegram-feedback error-text" role="alert">{error}</p>}
    </div>
  </Card>;
}

function Modal({ title, subtitle, onClose, children }: { title: string; subtitle?: string; onClose: () => void; children: ReactNode }) {
  useEffect(() => { const handler = (event: KeyboardEvent) => { if (event.key === 'Escape') onClose(); }; window.addEventListener('keydown', handler); return () => window.removeEventListener('keydown', handler); }, [onClose]);
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}><section className="modal" role="dialog" aria-modal="true" aria-labelledby="modal-title"><div className="modal-heading"><div><h2 id="modal-title">{title}</h2>{subtitle && <p>{subtitle}</p>}</div><button className="icon-btn" aria-label="Закрити" onClick={onClose}><X size={19} /></button></div>{children}</section></div>;
}
function csvCell(value: string | number) { return `"${String(value).replaceAll('"', '""')}"`; }
function downloadCsv(filename: string, rows: string[]) { const blob = new Blob(['\ufeff', rows.join('\r\n')], { type: 'text/csv;charset=utf-8' }); const url = URL.createObjectURL(blob); const anchor = document.createElement('a'); anchor.href = url; anchor.download = filename; anchor.click(); URL.revokeObjectURL(url); }
