import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  AdminDashboard,
  AgentDashboard,
  AiClassifyResponse,
  AiChatMessage,
  AiChatResponse,
  AiTicketDraft,
  AppNotification,
  AuditLogEntry,
  Category,
  Department,
  DuplicateSuggestion,
  EmployeeDashboard,
  Holiday,
  KnowledgeArticle,
  PagedResult,
  SlaPolicy,
  TicketAttachment,
  TicketComment,
  TicketDetail,
  TicketHistory,
  TicketPriority,
  TicketRating,
  TicketStatus,
  TicketSummary,
  UserDetail,
  UserSummary
} from '../models/models';

@Injectable({ providedIn: 'root' })
export class TicketApiService {
  private readonly http = inject(HttpClient);

  list(filters: Record<string, string | number | boolean | undefined | null>): Observable<PagedResult<TicketSummary>> {
    let params = new HttpParams();
    Object.entries(filters).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') {
        params = params.set(k, String(v));
      }
    });
    return this.http.get<PagedResult<TicketSummary>>('/api/tickets', { params });
  }

  getById(id: number): Observable<TicketDetail> {
    return this.http.get<TicketDetail>(`/api/tickets/${id}`);
  }

  create(payload: {
    title: string;
    description: string;
    priority: TicketPriority;
    categoryId: number;
    subCategoryId?: number | null;
    departmentId?: number | null;
  }): Observable<TicketDetail> {
    return this.http.post<TicketDetail>('/api/tickets', payload);
  }

  changeStatus(id: number, newStatus: TicketStatus, rowVersion: number, reason?: string): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/status`, { newStatus, reason, rowVersion });
  }

  cancel(id: number, reason?: string): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/cancel`, { reason });
  }

  reopen(id: number, reason?: string): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/reopen`, { reason });
  }

  assign(id: number, agentId: string, notes?: string): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/assign`, { agentId, notes });
  }

  transfer(id: number, targetAgentId: string, notes?: string): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/transfer`, { targetAgentId, notes });
  }

  accept(id: number): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/accept`, {});
  }

  reject(id: number, reason?: string): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/reject`, { reason });
  }

  linkParent(id: number, parentTicketId: number): Observable<TicketDetail> {
    return this.http.post<TicketDetail>(`/api/tickets/${id}/link-parent`, { parentTicketId });
  }

  getComments(id: number): Observable<TicketComment[]> {
    return this.http.get<TicketComment[]>(`/api/tickets/${id}/comments`);
  }

  addComment(id: number, content: string, isInternal: boolean): Observable<TicketComment> {
    return this.http.post<TicketComment>(`/api/tickets/${id}/comments`, { content, isInternal });
  }

  getHistory(id: number): Observable<TicketHistory[]> {
    return this.http.get<TicketHistory[]>(`/api/tickets/${id}/history`);
  }

  rate(id: number, score: number, feedback?: string): Observable<TicketRating> {
    return this.http.post<TicketRating>(`/api/tickets/${id}/rate`, { score, feedback });
  }

  checkDuplicates(categoryId: number, departmentId: number | null | undefined, title: string, description: string): Observable<DuplicateSuggestion[]> {
    let params = new HttpParams()
      .set('categoryId', String(categoryId))
      .set('title', title)
      .set('description', description);
    if (departmentId) params = params.set('departmentId', String(departmentId));
    return this.http.get<DuplicateSuggestion[]>('/api/tickets/duplicates', { params });
  }

  getAttachments(ticketId: number): Observable<TicketAttachment[]> {
    return this.http.get<TicketAttachment[]>(`/api/tickets/${ticketId}/attachments`);
  }

  uploadAttachment(ticketId: number, file: File): Observable<TicketAttachment> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<TicketAttachment>(`/api/tickets/${ticketId}/attachments`, form);
  }

  downloadAttachment(ticketId: number, attachmentId: number): Observable<Blob> {
    return this.http.get(`/api/tickets/${ticketId}/attachments/${attachmentId}/download`, { responseType: 'blob' });
  }
}

@Injectable({ providedIn: 'root' })
export class LookupApiService {
  private readonly http = inject(HttpClient);

  getDepartments(): Observable<Department[]> {
    return this.http.get<Department[]>('/api/lookups/departments');
  }

  saveDepartment(payload: { id?: number; name: string; description?: string; isActive: boolean }): Observable<Department> {
    return payload.id
      ? this.http.put<Department>(`/api/lookups/departments/${payload.id}`, payload)
      : this.http.post<Department>('/api/lookups/departments', payload);
  }

  getCategories(): Observable<Category[]> {
    return this.http.get<Category[]>('/api/lookups/categories');
  }

  saveCategory(payload: { id?: number; name: string; description?: string; isActive: boolean }): Observable<Category> {
    return payload.id
      ? this.http.put<Category>(`/api/lookups/categories/${payload.id}`, payload)
      : this.http.post<Category>('/api/lookups/categories', payload);
  }

  getSlaPolicies(): Observable<SlaPolicy[]> {
    return this.http.get<SlaPolicy[]>('/api/lookups/sla-policies');
  }

  updateSlaPolicy(id: number, payload: { responseTimeMinutes: number; resolutionTimeMinutes: number; isActive: boolean }): Observable<SlaPolicy> {
    return this.http.put<SlaPolicy>(`/api/lookups/sla-policies/${id}`, payload);
  }

  getHolidays(): Observable<Holiday[]> {
    return this.http.get<Holiday[]>('/api/lookups/holidays');
  }

  createHoliday(payload: { name: string; date: string; isRecurring: boolean }): Observable<Holiday> {
    return this.http.post<Holiday>('/api/lookups/holidays', payload);
  }

  deleteHoliday(id: number): Observable<void> {
    return this.http.delete<void>(`/api/lookups/holidays/${id}`);
  }
}

@Injectable({ providedIn: 'root' })
export class UserApiService {
  private readonly http = inject(HttpClient);

  list(paramsObj: Record<string, string | number | boolean | undefined> = {}): Observable<PagedResult<UserSummary>> {
    let params = new HttpParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params = params.set(k, String(v));
    });
    return this.http.get<PagedResult<UserSummary>>('/api/users', { params });
  }

  getById(id: string): Observable<UserDetail> {
    return this.http.get<UserDetail>(`/api/users/${id}`);
  }

  create(payload: { fullName: string; email: string; password: string; employeeId: string; departmentId?: number | null; role: string }): Observable<UserDetail> {
    return this.http.post<UserDetail>('/api/users', payload);
  }

  setActive(id: string, isActive: boolean): Observable<UserSummary> {
    return this.http.patch<UserSummary>(`/api/users/${id}/active`, { isActive });
  }

  updateSkills(id: string, categoryIds: number[]): Observable<UserDetail> {
    return this.http.put<UserDetail>(`/api/users/${id}/skills`, { categoryIds });
  }

  updateMyAvailability(isAvailable: boolean): Observable<UserSummary> {
    return this.http.patch<UserSummary>('/api/users/me/availability', { isAvailable });
  }
}

@Injectable({ providedIn: 'root' })
export class KbApiService {
  private readonly http = inject(HttpClient);

  search(search?: string, categoryId?: number): Observable<KnowledgeArticle[]> {
    let params = new HttpParams();
    if (search) params = params.set('search', search);
    if (categoryId) params = params.set('categoryId', String(categoryId));
    return this.http.get<KnowledgeArticle[]>('/api/kb', { params });
  }

  suggest(text: string): Observable<KnowledgeArticle[]> {
    return this.http.get<KnowledgeArticle[]>('/api/kb/suggest', { params: { text } });
  }

  create(payload: { title: string; content: string; keywords: string; categoryId?: number | null; isPublished: boolean }): Observable<KnowledgeArticle> {
    return this.http.post<KnowledgeArticle>('/api/kb', payload);
  }

  feedback(id: number, isHelpful: boolean): Observable<KnowledgeArticle> {
    return this.http.post<KnowledgeArticle>(`/api/kb/${id}/feedback`, { isHelpful });
  }
}

@Injectable({ providedIn: 'root' })
export class DashboardApiService {
  private readonly http = inject(HttpClient);

  getEmployee(): Observable<EmployeeDashboard> {
    return this.http.get<EmployeeDashboard>('/api/dashboard/employee');
  }

  getAgent(): Observable<AgentDashboard> {
    return this.http.get<AgentDashboard>('/api/dashboard/agent');
  }

  getAdmin(): Observable<AdminDashboard> {
    return this.http.get<AdminDashboard>('/api/dashboard/admin');
  }

  exportExcel(): Observable<Blob> {
    return this.http.get('/api/reports/export/excel', { responseType: 'blob' });
  }

  exportPdf(): Observable<Blob> {
    return this.http.get('/api/reports/export/pdf', { responseType: 'blob' });
  }
}

@Injectable({ providedIn: 'root' })
export class NotificationApiService {
  private readonly http = inject(HttpClient);

  list(unreadOnly = false): Observable<AppNotification[]> {
    return this.http.get<AppNotification[]>('/api/notifications', { params: { unreadOnly } });
  }

  unreadCount(): Observable<{ unreadCount: number }> {
    return this.http.get<{ unreadCount: number }>('/api/notifications/unread-count');
  }

  markAsRead(id: number): Observable<void> {
    return this.http.patch<void>(`/api/notifications/${id}/read`, {});
  }

  markAllAsRead(): Observable<void> {
    return this.http.patch<void>('/api/notifications/read-all', {});
  }
}

@Injectable({ providedIn: 'root' })
export class AuditLogApiService {
  private readonly http = inject(HttpClient);

  list(page = 1, pageSize = 25, entityType?: string): Observable<PagedResult<AuditLogEntry>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (entityType) params = params.set('entityType', entityType);
    return this.http.get<PagedResult<AuditLogEntry>>('/api/audit-logs', { params });
  }
}

@Injectable({ providedIn: 'root' })
export class AiApiService {
  private readonly http = inject(HttpClient);

  classify(title: string, description: string): Observable<AiClassifyResponse> {
    return this.http.post<AiClassifyResponse>('/api/ai/classify', { title, description });
  }

  chat(message: string, conversation: AiChatMessage[]): Observable<AiChatResponse> {
    return this.http.post<AiChatResponse>('/api/ai-assistant/chat', {
      message,
      conversation
    });
  }

  prepareTicket(
    conversation: AiChatMessage[],
    issueSummary?: string
  ): Observable<AiTicketDraft> {
    return this.http.post<AiTicketDraft>('/api/ai-assistant/prepare-ticket', {
      conversation,
      issueSummary
    });
  }

  feedback(
    conversation: AiChatMessage[],
    isResolved: boolean,
    issueSummary?: string
  ): Observable<AiChatResponse> {
    return this.http.post<AiChatResponse>('/api/ai-assistant/feedback', {
      conversation,
      isResolved,
      issueSummary
    });
  }
}
