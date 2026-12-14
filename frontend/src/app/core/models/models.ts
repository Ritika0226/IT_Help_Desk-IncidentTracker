export enum TicketStatus {
  Open = 0,
  Assigned = 1,
  InProgress = 2,
  Pending = 3,
  Resolved = 4,
  Closed = 5,
  Reopened = 6,
  Cancelled = 7
}

export enum TicketPriority {
  Low = 0,
  Medium = 1,
  High = 2,
  Critical = 3
}

export const STATUS_LABELS: Record<number, string> = {
  [TicketStatus.Open]: 'Open',
  [TicketStatus.Assigned]: 'Assigned',
  [TicketStatus.InProgress]: 'InProgress',
  [TicketStatus.Pending]: 'Pending',
  [TicketStatus.Resolved]: 'Resolved',
  [TicketStatus.Closed]: 'Closed',
  [TicketStatus.Reopened]: 'Reopened',
  [TicketStatus.Cancelled]: 'Cancelled'
};

export const PRIORITY_LABELS: Record<number, string> = {
  [TicketPriority.Low]: 'Low',
  [TicketPriority.Medium]: 'Medium',
  [TicketPriority.High]: 'High',
  [TicketPriority.Critical]: 'Critical'
};

export interface AuthUser {
  userId: string;
  email: string;
  fullName: string;
  roles: string[];
  expiresAtUtc: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  userId: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface MessageResponse {
  message: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface Department {
  id: number;
  name: string;
  description?: string;
  isActive: boolean;
}

export interface SubCategory {
  id: number;
  name: string;
  description?: string;
  categoryId: number;
  isActive: boolean;
}

export interface Category {
  id: number;
  name: string;
  description?: string;
  isActive: boolean;
  subCategories: SubCategory[];
}

export interface SlaPolicy {
  id: number;
  priority: TicketPriority;
  responseTimeMinutes: number;
  resolutionTimeMinutes: number;
  isActive: boolean;
}

export interface Holiday {
  id: number;
  name: string;
  date: string;
  isRecurring: boolean;
}

export interface TicketSla {
  responseDeadlineUtc: string;
  resolutionDeadlineUtc: string;
  firstResponseAtUtc?: string;
  pausedAtUtc?: string;
  totalPausedMinutes: number;
  warningSent: boolean;
  isBreached: boolean;
  breachedAtUtc?: string;
}

export interface TicketRating {
  score: number;
  feedback?: string;
  createdAtUtc: string;
}

export interface TicketSummary {
  id: number;
  ticketNumber: string;
  title: string;
  priority: TicketPriority;
  status: TicketStatus;
  categoryId: number;
  categoryName: string;
  subCategoryName?: string;
  departmentId?: number;
  departmentName?: string;
  createdById: string;
  createdByName: string;
  assignedToId?: string;
  assignedToName?: string;
  escalationLevel: number;
  isSlaBreached: boolean;
  resolutionDeadlineUtc?: string;
  createdAtUtc: string;
  resolvedAtUtc?: string;
  rowVersion: number;
}

export interface TicketDetail {
  id: number;
  ticketNumber: string;
  title: string;
  description: string;
  priority: TicketPriority;
  status: TicketStatus;
  categoryId: number;
  categoryName: string;
  subCategoryId?: number;
  subCategoryName?: string;
  departmentId?: number;
  departmentName?: string;
  createdById: string;
  createdByName: string;
  assignedToId?: string;
  assignedToName?: string;
  parentTicketId?: number;
  parentTicketNumber?: string;
  escalationLevel: number;
  createdAtUtc: string;
  updatedAtUtc?: string;
  resolvedAtUtc?: string;
  closedAtUtc?: string;
  rowVersion: number;
  sla?: TicketSla;
  rating?: TicketRating;
}

export interface TicketComment {
  id: number;
  authorId: string;
  authorName: string;
  content: string;
  isInternal: boolean;
  createdAtUtc: string;
}

export interface TicketHistory {
  id: number;
  changedById: string;
  changedByName: string;
  action: string;
  oldValue?: string;
  newValue?: string;
  timestampUtc: string;
}

export interface TicketAttachment {
  id: number;
  originalFileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedByName: string;
  uploadedAtUtc: string;
}

export interface DuplicateSuggestion {
  ticketId: number;
  ticketNumber: string;
  title: string;
  status: TicketStatus;
  similarityScore: number;
  createdAtUtc: string;
}

export interface KnowledgeArticle {
  id: number;
  title: string;
  content: string;
  keywords: string;
  categoryId?: number;
  categoryName?: string;
  authorName: string;
  isPublished: boolean;
  helpfulCount: number;
  notHelpfulCount: number;
  createdAtUtc: string;
  updatedAtUtc?: string;
}

export interface AiClassifyResponse {
  suggestedCategoryId?: number;
  suggestedCategoryName: string;
  suggestedSubCategoryId?: number;
  suggestedSubCategoryName?: string;
  suggestedPriority: TicketPriority;
  confidence: number;
  troubleshootingTips: string[];
  provider: string;
}

export interface AiChatMessage {
  role: 'employee' | 'assistant';
  content: string;
}

export interface AiTicketDraft {
  title: string;
  description: string;
  categoryId: number;
  categoryName: string;
  subCategoryId?: number;
  subCategoryName?: string;
  priority: TicketPriority;
  probableCause: string;
  troubleshootingSteps: string[];
  attemptedSteps: string[];
}

export interface AiChatResponse {
  message: string;
  followUpQuestion?: string;
  suggestedQuestions: string[];
  troubleshootingSteps: string[];
  probableCause?: string;
  isResolved: boolean;
  readyForTicket: boolean;
  ticketDraft?: AiTicketDraft;
  provider: string;
}

export interface AppNotification {
  id: number;
  ticketId?: number;
  title: string;
  message: string;
  isRead: boolean;
  createdAtUtc: string;
  readAtUtc?: string;
}

export interface UserSummary {
  id: string;
  fullName: string;
  email: string;
  employeeId: string;
  departmentId?: number;
  departmentName?: string;
  isActive: boolean;
  isAvailable: boolean;
  roles: string[];
  createdAtUtc: string;
}

export interface UserDetail extends UserSummary {
  emailConfirmed: boolean;
  skills: { categoryId: number; categoryName: string; proficiencyLevel: number }[];
  lastAssignedAtUtc?: string;
}

export interface EmployeeDashboard {
  totalTickets: number;
  openTickets: number;
  inProgressTickets: number;
  resolvedTickets: number;
  closedTickets: number;
}

export interface AgentDashboard {
  assignedActiveCount: number;
  overdueCount: number;
  criticalAssignedCount: number;
  unassignedQueueCount: number;
  resolvedByMeCount: number;
  averageResolutionHours: number;
}

export interface LabelCount { label: string; count: number; }
export interface MonthlyTrend { month: string; createdCount: number; resolvedCount: number; }
export interface AgentPerformance {
  agentId: string;
  agentName: string;
  activeCount: number;
  resolvedCount: number;
  breachedCount: number;
}

export interface AdminDashboard {
  totalTickets: number;
  openTickets: number;
  resolvedTickets: number;
  breachedTickets: number;
  slaCompliancePercent: number;
  averageFirstResponseMinutes: number;
  averageResolutionHours: number;
  reopenedPercent: number;
  byStatus: LabelCount[];
  byPriority: LabelCount[];
  byDepartment: LabelCount[];
  byCategory: LabelCount[];
  agentWorkload: AgentPerformance[];
  monthlyTrend: MonthlyTrend[];
}

export interface AuditLogEntry {
  id: number;
  userId?: string;
  action: string;
  entityType: string;
  entityId: string;
  oldValue?: string;
  newValue?: string;
  timestampUtc: string;
  ipAddress?: string;
}
