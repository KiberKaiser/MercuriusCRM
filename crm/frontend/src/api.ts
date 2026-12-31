export type AuthUser = {
  accessToken: string;
  userId: string;
  login: string;
  firstName: string;
  lastName: string;
  email: string | null;
  role: 'Owner' | 'Manager' | 'Executor';
};

export function authDisplayName(user: Pick<AuthUser, 'login' | 'firstName' | 'lastName'>): string {
  return [user.firstName, user.lastName].filter(Boolean).join(' ') || user.login;
}

export type WorkspaceData = {
  clients: Client[];
  proposals: Proposal[];
  expenses: Expense[];
  projects: Project[];
  entries: TimeEntry[];
  invoices: Invoice[];
  payments: Payment[];
  messages: ChatMessage[];
  team: TeamMember[];
  projectAssignments: ProjectAssignment[];
  milestones: ProjectMilestone[];
  retainerPeriods: RetainerPeriod[];
  activities: ActivityEvent[];
  timer: { id?: string; projectId: string; note: string; startedAt: string } | null;
};

export type Client = { id: string; name: string; company: string; email: string; phone?: string; color: string };
export type ProposalStatus = 'Draft' | 'Sent' | 'Accepted' | 'Declined' | 'Converted';
export type ProposalItem = { id: string; name: string; quantity: number; unitPrice: number; amount: number };
export type Proposal = { id: string; clientId: string; projectId: string; name: string; status: ProposalStatus; total: number; deadline: string; items: ProposalItem[] };
export type ExpenseCategory = 'Software' | 'Equipment' | 'Travel' | 'Fees' | 'Taxes' | 'Other';
export type Expense = { id: string; projectId: string | null; description: string; category: ExpenseCategory; amount: number; currency: string; spentOn: string };
export type ProjectStatus = 'Discussion' | 'In Progress' | 'In Review' | 'Completed' | 'Paid';
export type ProjectType = 'Hourly' | 'Fixed' | 'Retainer';
export type Project = { id: string; name: string; clientId: string; type: ProjectType; status: ProjectStatus; deadline: string; budget: number; hours: number; limit: number; rate: number; color: string };
export type TimeEntry = { id: string; projectId: string; note: string; date: string; hours: number; status: string; userId?: string };
export type Invoice = { id: string; number: string; projectId: string; amount: number; status: 'Draft' | 'Sent' | 'Partial' | 'Paid'; issued: string; due: string; paid: number };
export type Payment = { id: string; invoiceId: string; amount: number; paidOn: string };
export type ChatMessage = { id: string; projectId: string; author: string; message: string; time: string };
export type TeamMember = { id: string; email: string | null; login: string; displayName: string; role: string };
export type ProjectAssignment = { projectId: string; userId: string; email: string | null; login: string; displayName: string; role: string; costRate: number; clientRate: number };
export type ProjectMilestone = { id: string; projectId: string; name: string; amount: number; status: 'Planned' | 'Completed' | 'Invoiced' | 'Paid'; dueOn: string; invoiceId: string; invoiceNumber: string };
export type RetainerPeriod = { id: string; projectId: string; startOn: string; endOn: string; amount: number; hoursIncluded: number; hoursLogged: number; status: 'Draft' | 'Sent' | 'Partial' | 'Paid'; invoiceId: string; invoiceNumber: string };
export type ActivityEvent = { id: string; eventType: string; summary: string; occurredAt: string };
export type TelegramBotStatus = { isConfigured: boolean; botUsername: string | null };
export type ProjectTelegramStatus = { isBotConfigured: boolean; isLinked: boolean; linkedAt: string | null };
export type TelegramConnectLink = { startUrl: string; expiresAt: string };
export type TelegramConversation = {
  id: string;
  clientId: string;
  title: string;
  label: string | null;
  telegramUsername: string | null;
  clientName: string;
  phoneNumber: string | null;
  lastMessage: string | null;
  lastMessageAt: string;
};
export type TelegramConversationMessage = {
  id: number;
  authorName: string;
  text: string;
  messageType: 'text' | 'photo' | 'document' | 'voice' | 'emoji';
  fileName: string | null;
  mimeType: string | null;
  fileSize: number | null;
  caption: string | null;
  isFromClient: boolean;
  createdAt: string;
};

function parseExpenseCategory(value: unknown): ExpenseCategory {
  switch (value) {
    case 'Software':
    case 'Equipment':
    case 'Travel':
    case 'Fees':
    case 'Taxes':
    case 'Other':
      return value;
    default:
      throw new Error('The API returned an unsupported expense category.');
  }
}

type ApiProject = {
  id: string; clientId: string; clientName?: string; name: string; status: string; billingType: string; deadline: string | null;
  budgetCents?: number; rateCents?: number; hourLimit?: number | null;
};

export class ApiError extends Error {
  constructor(message: string, readonly status: number) {
    super(message);
  }
}

export const SESSION_EXPIRED_EVENT = 'mercurius:session-expired';

function notifySessionExpired(): void {
  if (typeof window === 'undefined') return;
  window.dispatchEvent(new CustomEvent(SESSION_EXPIRED_EVENT));
}

async function request<T>(path: string, token?: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers);
  if (init?.body && !(init.body instanceof FormData) && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (token) headers.set('Authorization', `Bearer ${token}`);
  const response = await fetch(path, { ...init, headers });
  if (!response.ok) {
    const text = await response.text();
    let message = text || `Request failed (${response.status})`;
    try {
      const payload: unknown = JSON.parse(text);
      if (payload && typeof payload === 'object' && 'errors' in payload) {
        const errors = (payload as { errors?: Record<string, string[]> }).errors;
        if (errors) message = Object.values(errors).flat().join(' ');
      } else if (payload && typeof payload === 'object' && 'error' in payload) {
        message = String((payload as { error: unknown }).error);
      } else if (payload && typeof payload === 'object' && 'detail' in payload) {
        message = String((payload as { detail: unknown }).detail);
      } else if (payload && typeof payload === 'object' && 'title' in payload) {
        message = String((payload as { title: unknown }).title);
      }
    } catch {
      // Keep the response text when the server does not return JSON.
    }
    if (response.status === 401 && !path.startsWith('/api/auth/')) notifySessionExpired();
    throw new ApiError(message, response.status);
  }
  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}

export function signIn(login: string, password: string) {
  return request<AuthUser>('/api/auth/login', undefined, { method: 'POST', body: JSON.stringify({ login, password }) }).catch(error => {
    if (error instanceof ApiError && error.status === 401) {
      throw new Error('Incorrect login or password.');
    }
    throw error;
  });
}

function mapTeamMember(member: Record<string, unknown>): TeamMember {
  const displayName = [member.firstName, member.lastName]
    .filter((name): name is string => typeof name === 'string' && Boolean(name.trim()))
    .join(' ');
  const login = String(member.userName ?? '');
  return {
    id: String(member.id),
    email: typeof member.email === 'string' ? member.email : null,
    login,
    displayName: displayName || login,
    role: String(member.role ?? ''),
  };
}

export function listTeamMembers(user: AuthUser): Promise<TeamMember[]> {
  return request<Record<string, unknown>[]>('/api/team', user.accessToken).then(members => members.map(mapTeamMember));
}

export function signUp(login: string, firstName: string, lastName: string, password: string, workspaceName: string) {
  return request<AuthUser>('/api/auth/register', undefined, { method: 'POST', body: JSON.stringify({ login, firstName, lastName, password, workspaceName }) });
}

export function acceptInvitation(email: string, login: string, firstName: string, lastName: string, password: string, token: string) {
  return request<AuthUser>('/api/auth/accept-invitation', undefined, { method: 'POST', body: JSON.stringify({ email, login, firstName, lastName, password, token }) });
}

export function getTelegramBotStatus(user: AuthUser) {
  return request<TelegramBotStatus>('/api/telegram/bot', user.accessToken);
}

export function configureTelegramBot(user: AuthUser, botToken: string) {
  return request<TelegramBotStatus>('/api/telegram/bot', user.accessToken, {
    method: 'PUT',
    body: JSON.stringify({ botToken }),
  });
}

export function removeTelegramBot(user: AuthUser) {
  return request<void>('/api/telegram/bot', user.accessToken, { method: 'DELETE' });
}

export function listTelegramConversations(user: AuthUser) {
  return request<TelegramConversation[]>('/api/telegram/conversations', user.accessToken);
}

export function listTelegramConversationMessages(user: AuthUser, conversationId: string) {
  return request<TelegramConversationMessage[]>(
    `/api/telegram/conversations/${encodeURIComponent(conversationId)}/messages`,
    user.accessToken,
  );
}

export function sendTelegramConversationMessage(user: AuthUser, conversationId: string, message: string) {
  return request<TelegramConversationMessage>(
    `/api/telegram/conversations/${encodeURIComponent(conversationId)}/messages`,
    user.accessToken,
    { method: 'POST', body: JSON.stringify({ message }) },
  );
}

export async function sendTelegramConversationMedia(
  user: AuthUser,
  conversationId: string,
  file: File,
  caption?: string,
) {
  const form = new FormData();
  form.append('file', file);
  if (caption) form.append('caption', caption);
  return request<TelegramConversationMessage>(
    `/api/telegram/conversations/${encodeURIComponent(conversationId)}/media`,
    user.accessToken,
    { method: 'POST', body: form },
  );
}

export async function downloadTelegramConversationMedia(
  user: AuthUser,
  conversationId: string,
  messageId: number,
  fileName?: string | null,
) {
  const response = await fetch(
    `/api/telegram/conversations/${encodeURIComponent(conversationId)}/messages/${messageId}/media`,
    { headers: { Authorization: `Bearer ${user.accessToken}` } },
  );
  if (!response.ok) throw new ApiError('Failed to download the attachment.', response.status);
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = fileName || 'attachment';
  anchor.click();
  URL.revokeObjectURL(url);
}

export function setTelegramConversationLabel(user: AuthUser, conversationId: string, label: string | null) {
  return request<TelegramConversation>(
    `/api/telegram/conversations/${encodeURIComponent(conversationId)}/label`,
    user.accessToken,
    { method: 'PATCH', body: JSON.stringify({ label }) },
  );
}

export function deleteTelegramConversation(user: AuthUser, conversationId: string) {
  return request<void>(
    `/api/telegram/conversations/${encodeURIComponent(conversationId)}`,
    user.accessToken,
    { method: 'DELETE' },
  );
}

export function clearTelegramConversationHistory(user: AuthUser, conversationId: string) {
  return request<void>(
    `/api/telegram/conversations/${encodeURIComponent(conversationId)}/messages`,
    user.accessToken,
    { method: 'DELETE' },
  );
}

export function getProjectTelegramStatus(user: AuthUser, projectId: string) {
  return request<ProjectTelegramStatus>(`/api/projects/${projectId}/telegram`, user.accessToken);
}

export function createProjectTelegramLink(user: AuthUser, projectId: string) {
  return request<TelegramConnectLink>(`/api/projects/${projectId}/telegram/connect`, user.accessToken, { method: 'POST' });
}

export function removeProjectTelegramLink(user: AuthUser, projectId: string) {
  return request<void>(`/api/projects/${projectId}/telegram`, user.accessToken, { method: 'DELETE' });
}

export async function loadWorkspace(user: AuthUser): Promise<WorkspaceData> {
  const [rawProjects, rawEntries] = await Promise.all([
    request<ApiProject[]>('/api/projects', user.accessToken),
    request<Record<string, unknown>[]>('/api/time', user.accessToken),
  ]);
  const isExecutor = user.role === 'Executor';
  let rawClients: Record<string, unknown>[] = [];
  let rawInvoices: Record<string, unknown>[] = [];
  let rawPayments: Record<string, unknown>[] = [];
  let team: TeamMember[] = [];
  let dashboard: { activity: Record<string, unknown>[] } = { activity: [] };
  let rawProjectMembers: Record<string, unknown>[][] = [];
  let rawProjectMilestones: { projectId: string; items: Record<string, unknown>[] }[] = [];
  let rawRetainerPeriods: { projectId: string; items: Record<string, unknown>[] }[] = [];
  let rawProposals: Record<string, unknown>[] = [];
  let rawExpenses: Record<string, unknown>[] = [];
  if (!isExecutor) {
    [rawClients, rawInvoices, rawPayments, team, dashboard, rawProjectMembers, rawProjectMilestones, rawRetainerPeriods, rawProposals, rawExpenses] = await Promise.all([
      request<Record<string, unknown>[]>('/api/clients', user.accessToken),
      request<Record<string, unknown>[]>('/api/invoices', user.accessToken),
      request<Record<string, unknown>[]>('/api/payments', user.accessToken),
      listTeamMembers(user),
      request<{ activity: Record<string, unknown>[] }>('/api/dashboard', user.accessToken),
      Promise.all(rawProjects.map(project =>
        request<Record<string, unknown>[]>(`/api/projects/${project.id}/members`, user.accessToken))),
      Promise.all(rawProjects.filter(project => project.billingType === 'Fixed').map(async project => ({
        projectId: project.id,
        items: await request<Record<string, unknown>[]>(`/api/projects/${project.id}/milestones`, user.accessToken),
      }))),
      Promise.all(rawProjects.filter(project => project.billingType === 'Retainer').map(async project => ({
        projectId: project.id,
        items: await request<Record<string, unknown>[]>(`/api/projects/${project.id}/retainer-periods`, user.accessToken),
      }))),
      request<Record<string, unknown>[]>('/api/proposals', user.accessToken),
      request<Record<string, unknown>[]>('/api/expenses', user.accessToken),
    ]);
  }

  const entries = rawEntries.map(entry => ({
    id: String(entry.id),
    projectId: String(entry.projectId),
    note: String(entry.description ?? ''),
    date: String(entry.startedAt ?? '').slice(0, 10),
    hours: Number(entry.hours ?? 0),
    status: entry.invoiceId ? 'Billed' : entry.isConfirmed ? 'Confirmed' : 'Draft',
    userId: String(entry.userId ?? ''),
  }));
  const hoursByProject = new Map<string, number>();
  for (const entry of entries) hoursByProject.set(entry.projectId, (hoursByProject.get(entry.projectId) ?? 0) + entry.hours);
  const colors = ['violet', 'orange', 'blue', 'green'];
  const clients = isExecutor
    ? [...new Map(rawProjects.map(project => [project.clientId, project.clientName ?? ''])).entries()]
      .map(([clientId, name], index) => ({ id: clientId, name, company: name, email: '', color: colors[index % colors.length] }))
    : (rawClients as Record<string, unknown>[]).map((client, index) => ({
      id: String(client.id), name: String(client.name), company: String(client.company ?? client.name),
        email: String(client.email ?? ''), phone: String(client.phone ?? ''), color: colors[index % colors.length],
    }));
  const projects = rawProjects.map((project, index) => ({
    id: project.id,
    name: project.name,
    clientId: project.clientId,
    type: ({ Hourly: 'Hourly', Fixed: 'Fixed', Retainer: 'Retainer' } as const)[project.billingType as 'Hourly' | 'Fixed' | 'Retainer'],
    status: ({ Discussion: 'Discussion', InProgress: 'In Progress', InReview: 'In Review', Completed: 'Completed', Paid: 'Paid' } as const)[project.status as 'Discussion' | 'InProgress' | 'InReview' | 'Completed' | 'Paid'],
    deadline: project.deadline?.slice(0, 10) ?? '',
    budget: Number(project.budgetCents ?? 0) / 100,
    hours: hoursByProject.get(project.id) ?? 0,
    limit: Number(project.hourLimit ?? 0),
    rate: Number(project.rateCents ?? 0) / 100,
    color: colors[index % colors.length],
  }));
  const invoices = (rawInvoices as Record<string, unknown>[]).map(view => {
    const invoice = view.invoice as Record<string, unknown>;
    const balance = Number(view.balanceCents ?? 0);
    return {
      id: String(invoice.id), number: String(invoice.number), projectId: String(invoice.projectId ?? ''),
      amount: Number(invoice.totalCents ?? 0) / 100,
      status: ({ Draft: 'Draft', Sent: 'Sent', Partial: 'Partial', Paid: 'Paid' } as const)[String(invoice.status) as 'Draft' | 'Sent' | 'Partial' | 'Paid'],
      issued: String(invoice.issuedOn).slice(0, 10), due: String(invoice.dueOn).slice(0, 10),
      paid: (Number(invoice.totalCents ?? 0) - balance) / 100,
    };
  });
  const payments = (rawPayments as Record<string, unknown>[]).map(payment => ({
    id: String(payment.id), invoiceId: String(payment.invoiceId),
    amount: Number(payment.amountCents ?? 0) / 100, paidOn: String(payment.paidOn).slice(0, 10),
  }));
  const projectAssignments = rawProjectMembers.flatMap((members, index) => members.map(member => ({
    projectId: rawProjects[index].id,
    userId: String(member.userId),
    email: typeof member.email === 'string' ? member.email : null,
    login: String(member.login ?? ''),
    displayName: [member.firstName, member.lastName].filter((name): name is string => typeof name === 'string' && Boolean(name.trim())).join(' ') || String(member.login ?? ''),
    role: String(member.role ?? ''),
    costRate: Number(member.costRateCents ?? 0) / 100,
    clientRate: Number(member.clientRateCents ?? 0) / 100,
  })));
  const milestones = rawProjectMilestones.flatMap(({ projectId, items }) => items.map(item => ({
    id: String(item.id),
    projectId,
    name: String(item.name),
    amount: Number(item.amountCents ?? 0) / 100,
    status: ({ Planned: 'Planned', Completed: 'Completed', Invoiced: 'Invoiced', Paid: 'Paid' } as const)[String(item.status) as 'Planned' | 'Completed' | 'Invoiced' | 'Paid'],
    dueOn: String(item.dueOn ?? '').slice(0, 10),
    invoiceId: String(item.invoiceId ?? ''),
    invoiceNumber: String(item.invoiceNumber ?? ''),
  })));
  const retainerPeriods = rawRetainerPeriods.flatMap(({ projectId, items }) => items.map(item => ({
    id: String(item.id),
    projectId,
    startOn: String(item.startOn).slice(0, 10),
    endOn: String(item.endOn).slice(0, 10),
    amount: Number(item.amountCents ?? 0) / 100,
    hoursIncluded: Number(item.hoursIncluded ?? 0),
    hoursLogged: Number(item.hoursLogged ?? 0),
    status: ({ Draft: 'Draft', Sent: 'Sent', Partial: 'Partial', Paid: 'Paid' } as const)[String(item.status) as 'Draft' | 'Sent' | 'Partial' | 'Paid'],
    invoiceId: String(item.invoiceId ?? ''),
    invoiceNumber: String(item.invoiceNumber ?? ''),
  })));
  const proposals = rawProposals.map(proposal => ({
    id: String(proposal.id),
    clientId: String(proposal.clientId),
    projectId: String(proposal.projectId ?? ''),
    name: String(proposal.name),
    status: ({ Draft: 'Draft', Sent: 'Sent', Accepted: 'Accepted', Declined: 'Declined', Converted: 'Converted' } as const)[String(proposal.status) as 'Draft' | 'Sent' | 'Accepted' | 'Declined' | 'Converted'],
    total: Number(proposal.totalCents ?? 0) / 100,
    deadline: String(proposal.deadline ?? '').slice(0, 10),
    items: Array.isArray(proposal.items) ? (proposal.items as Record<string, unknown>[]).map(item => ({
      id: String(item.id),
      name: String(item.name),
      quantity: Number(item.quantity ?? 0),
      unitPrice: Number(item.unitPriceCents ?? 0) / 100,
      amount: Number(item.amountCents ?? 0) / 100,
    })) : [],
  }));
  const expenses = rawExpenses.map(expense => ({
    id: String(expense.id),
    projectId: typeof expense.projectId === 'string' ? expense.projectId : null,
    description: String(expense.description),
    category: parseExpenseCategory(expense.category),
    amount: Number(expense.amountCents ?? 0) / 100,
    currency: String(expense.currency ?? 'USD'),
    spentOn: String(expense.spentOn).slice(0, 10),
  }));
  const messageLists = await Promise.all(projects.map(async project => {
    const messages = await request<Record<string, unknown>[]>(`/api/projects/${project.id}/messages`, user.accessToken);
    return messages.map(message => {
      const summary = String(message.summary ?? '');
      const separatorIndex = summary.indexOf('\u001f');
      return {
        id: String(message.id), projectId: project.id,
        author: separatorIndex >= 0 ? summary.slice(0, separatorIndex) : 'Team',
        message: separatorIndex >= 0 ? summary.slice(separatorIndex + 1) : summary,
        time: new Date(String(message.occurredAt)).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' }),
      };
    });
  }));
  const activities = dashboard.activity.map(event => ({
    id: String(event.id), eventType: String(event.eventType), summary: String(event.summary ?? '').split('\u001f').pop() ?? '',
    occurredAt: String(event.occurredAt),
  }));
  const active = rawEntries.find(entry => !entry.endedAt);
  return {
    clients, proposals, expenses, projects, entries: entries.filter(entry => rawEntries.find(raw => raw.id === entry.id)?.endedAt),
    invoices, payments, messages: messageLists.flat(), team, projectAssignments, milestones, retainerPeriods, activities,
    timer: active ? { id: String(active.id), projectId: String(active.projectId), note: String(active.description ?? ''), startedAt: String(active.startedAt) } : null,
  };
}

export function apiRequest<T>(user: AuthUser, path: string, method: string, body?: unknown) {
  return request<T>(path, user.accessToken, { method, ...(body === undefined ? {} : { body: JSON.stringify(body) }) });
}
