import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { TicketApiService, UserApiService } from '../../core/services/api.services';
import { AuthService } from '../../core/services/auth.service';
import {
  PRIORITY_LABELS,
  STATUS_LABELS,
  TicketAttachment,
  TicketComment,
  TicketDetail,
  TicketHistory,
  TicketStatus,
  UserSummary
} from '../../core/models/models';
import { SlaCountdownComponent } from '../../shared/components/sla-countdown.component';

@Component({
  selector: 'app-ticket-detail',
  standalone: true,
  imports: [
    CommonModule, FormsModule,
    MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule,
    MatSelectModule, MatCheckboxModule, MatIconModule, MatDividerModule,
    SlaCountdownComponent
  ],
  template: `
    <div class="page-container">
      @if (error()) { <div class="alert-error">{{ error() }}</div> }

      @if (ticket(); as t) {
        <div class="page-header">
          <div>
            <h1>{{ t.ticketNumber }} — {{ t.title }}</h1>
            <div class="flex-row mt-8">
              <span class="badge" [class]="'badge-' + pLabel(t.priority).toLowerCase()">{{ pLabel(t.priority) }}</span>
              <span class="badge" [class]="'badge-' + sLabel(t.status).toLowerCase()">{{ sLabel(t.status) }}</span>
              @if (t.sla) {
                <app-sla-countdown
                  [deadlineUtc]="t.sla.resolutionDeadlineUtc"
                  [isBreached]="t.sla.isBreached"
                  [isPaused]="t.status === 3"
                  [isCompleted]="t.status === 4 || t.status === 5 || t.status === 7" />
              }
              @if (t.escalationLevel > 0) {
                <span class="badge badge-critical">Escalation L{{ t.escalationLevel }}</span>
              }
            </div>
          </div>

          <div class="flex-row">
            @if (isStaff() && t.status === 1 && t.assignedToId === currentUserId()) {
              <button mat-flat-button color="primary" (click)="accept()">Accept</button>
              <button mat-stroked-button color="warn" (click)="reject()">Reject</button>
            }
            @if (isStaff() && (t.status === 2 || t.status === 3)) {
              @if (t.status === 2) {
                <button mat-stroked-button (click)="setStatus(3)">Set Pending</button>
                <button mat-flat-button color="primary" (click)="setStatus(4)">Resolve</button>
              } @else {
                <button mat-flat-button color="primary" (click)="setStatus(2)">Resume Work</button>
              }
            }
            @if (t.createdById === currentUserId() && t.status === 0) {
              <button mat-stroked-button color="warn" (click)="cancel()">Cancel Ticket</button>
            }
            @if (t.createdById === currentUserId() && t.status === 4) {
              <button mat-flat-button color="primary" (click)="setStatus(5)">Close Ticket</button>
              <button mat-stroked-button color="accent" (click)="reopen()">Reopen</button>
            }
            @if (t.createdById === currentUserId() && t.status === 5) {
              <button mat-stroked-button color="accent" (click)="reopen()">Reopen</button>
            }
          </div>
        </div>

        <div class="detail-grid">
          <div>
            <mat-card class="mb-16">
              <mat-card-header><mat-card-title>Description</mat-card-title></mat-card-header>
              <mat-card-content>
                <p class="desc-text">{{ t.description }}</p>
                <div class="meta-row">
                  <span><strong>Category:</strong> {{ t.categoryName }} {{ t.subCategoryName ? '/ ' + t.subCategoryName : '' }}</span>
                  <span><strong>Department:</strong> {{ t.departmentName || '-' }}</span>
                  <span><strong>Created By:</strong> {{ t.createdByName }}</span>
                  <span><strong>Assigned To:</strong> {{ t.assignedToName || 'Unassigned' }}</span>
                  @if (t.parentTicketNumber) {
                    <span><strong>Parent Ticket:</strong> {{ t.parentTicketNumber }}</span>
                  }
                </div>
              </mat-card-content>
            </mat-card>

            @if (t.createdById === currentUserId() && (t.status === 4 || t.status === 5) && !t.rating) {
              <mat-card class="mb-16">
                <mat-card-header><mat-card-title>Rate Resolution</mat-card-title></mat-card-header>
                <mat-card-content>
                  <div class="flex-row">
                    <mat-form-field appearance="outline">
                      <mat-label>Score (1-5)</mat-label>
                      <mat-select [(ngModel)]="ratingScore">
                        @for (s of [5,4,3,2,1]; track s) { <mat-option [value]="s">{{ s }} Stars</mat-option> }
                      </mat-select>
                    </mat-form-field>
                    <mat-form-field appearance="outline" class="grow">
                      <mat-label>Feedback (optional)</mat-label>
                      <input matInput [(ngModel)]="ratingFeedback">
                    </mat-form-field>
                    <button mat-flat-button color="primary" (click)="submitRating()">Submit Rating</button>
                  </div>
                </mat-card-content>
              </mat-card>
            }

            <mat-card class="mb-16">
              <mat-card-header><mat-card-title>Comments & Notes</mat-card-title></mat-card-header>
              <mat-card-content>
                @for (c of comments(); track c.id) {
                  <div class="comment-box" [class.internal]="c.isInternal">
                    <div class="comment-head">
                      <strong>{{ c.authorName }}</strong>
                      @if (c.isInternal) { <span class="badge badge-high">Internal Note</span> }
                      <span class="time">{{ c.createdAtUtc | date:'short' }}</span>
                    </div>
                    <p>{{ c.content }}</p>
                  </div>
                } @empty {
                  <p class="muted">No comments yet.</p>
                }

                <mat-divider class="my-12"></mat-divider>
                <mat-form-field appearance="outline" class="full-width">
                  <mat-label>Add comment</mat-label>
                  <textarea matInput rows="3" [(ngModel)]="commentText"></textarea>
                </mat-form-field>
                <div class="flex-row">
                  @if (isStaff()) {
                    <mat-checkbox [(ngModel)]="isInternalNote">Internal note (hidden from employee)</mat-checkbox>
                  }
                  <button mat-flat-button color="primary" (click)="postComment()" [disabled]="!commentText.trim()">Post</button>
                </div>
              </mat-card-content>
            </mat-card>

            <mat-card>
              <mat-card-header><mat-card-title>Attachments</mat-card-title></mat-card-header>
              <mat-card-content>
                <div class="flex-row mb-16">
                  <input type="file" (change)="uploadFile($event)">
                </div>
                @for (a of attachments(); track a.id) {
                  <div class="att-row">
                    <span>{{ a.originalFileName }} ({{ (a.sizeBytes / 1024) | number:'1.0-1' }} KB)</span>
                    <button mat-button color="primary" (click)="download(a)">Download</button>
                  </div>
                } @empty {
                  <p class="muted">No attachments.</p>
                }
              </mat-card-content>
            </mat-card>
          </div>

          <div>
            @if (isManagerOrAdmin() || (isAgent() && t.assignedToId === currentUserId())) {
              <mat-card class="mb-16">
                <mat-card-header><mat-card-title>Assignment & Linking</mat-card-title></mat-card-header>
                <mat-card-content>
                  @if (agents().length > 0) {
                    <mat-form-field appearance="outline" class="full-width">
                      <mat-label>Select Agent</mat-label>
                      <mat-select [(ngModel)]="selectedAgentId">
                        @for (ag of agents(); track ag.id) {
                          <mat-option [value]="ag.id">{{ ag.fullName }}</mat-option>
                        }
                      </mat-select>
                    </mat-form-field>
                    <div class="flex-row mb-16">
                      @if (isManagerOrAdmin()) {
                        <button mat-stroked-button color="primary" (click)="manualAssign()" [disabled]="!selectedAgentId">Assign</button>
                      }
                      @if (isAgent() && t.assignedToId === currentUserId()) {
                        <button mat-stroked-button color="accent" (click)="transfer()" [disabled]="!selectedAgentId">Transfer</button>
                      }
                    </div>
                  }

                  @if (isManagerOrAdmin()) {
                    <mat-form-field appearance="outline" class="full-width">
                      <mat-label>Parent Ticket ID</mat-label>
                      <input matInput type="number" [(ngModel)]="parentTicketIdInput">
                    </mat-form-field>
                    <button mat-stroked-button (click)="linkParent()" [disabled]="!parentTicketIdInput">Link Parent</button>
                  }
                </mat-card-content>
              </mat-card>
            }

            <mat-card>
              <mat-card-header><mat-card-title>Audit & Activity Timeline</mat-card-title></mat-card-header>
              <mat-card-content>
                @for (h of history(); track h.id) {
                  <div class="timeline-item">
                    <div class="tl-action">{{ h.action }}</div>
                    <div class="tl-detail">{{ h.oldValue ? h.oldValue + ' → ' : '' }}{{ h.newValue }}</div>
                    <div class="tl-meta">{{ h.changedByName }} • {{ h.timestampUtc | date:'short' }}</div>
                  </div>
                }
              </mat-card-content>
            </mat-card>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .detail-grid { display: grid; grid-template-columns: 2fr 1fr; gap: 20px; align-items: start; }
    @media (max-width: 960px) { .detail-grid { grid-template-columns: 1fr; } }
    .desc-text { white-space: pre-wrap; margin-bottom: 16px; }
    .meta-row { display: grid; grid-template-columns: 1fr 1fr; gap: 8px; font-size: 0.88rem; color: #475569; }
    .comment-box { padding: 10px 12px; border-radius: 8px; background: #f8fafc; margin-bottom: 10px; }
    .comment-box.internal { background: #fff7ed; border-left: 3px solid #ea580c; }
    .comment-head { display: flex; gap: 8px; align-items: center; font-size: 0.85rem; margin-bottom: 4px; }
    .time, .muted { color: #64748b; font-size: 0.82rem; }
    .timeline-item { border-left: 2px solid #cbd5e1; padding-left: 12px; margin-bottom: 12px; }
    .tl-action { font-weight: 600; font-size: 0.9rem; }
    .tl-detail { font-size: 0.85rem; }
    .tl-meta { font-size: 0.78rem; color: #64748b; }
    .att-row { display: flex; justify-content: space-between; align-items: center; padding: 6px 0; border-bottom: 1px solid #e2e8f0; }
    .alert-error { background: #fee2e2; color: #991b1b; padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; }
    .grow { flex: 1; }
    .mt-8 { margin-top: 8px; }
    .my-12 { margin: 12px 0; }
  `]
})
export class TicketDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly tickets = inject(TicketApiService);
  private readonly users = inject(UserApiService);
  private readonly auth = inject(AuthService);

  readonly ticket = signal<TicketDetail | null>(null);
  readonly comments = signal<TicketComment[]>([]);
  readonly history = signal<TicketHistory[]>([]);
  readonly attachments = signal<TicketAttachment[]>([]);
  readonly agents = signal<UserSummary[]>([]);
  readonly error = signal('');

  readonly currentUserId = computed(() => this.auth.currentUser()?.userId ?? '');
  readonly isStaff = computed(() => this.auth.hasAnyRole(['SupportAgent', 'SupportManager', 'ITAdmin', 'SuperAdmin']));
  readonly isAgent = computed(() => this.auth.hasAnyRole(['SupportAgent']));
  readonly isManagerOrAdmin = computed(() => this.auth.hasAnyRole(['SupportManager', 'ITAdmin', 'SuperAdmin']));

  commentText = '';
  isInternalNote = false;
  ratingScore = 5;
  ratingFeedback = '';
  selectedAgentId = '';
  parentTicketIdInput: number | null = null;

  private ticketId = 0;

  ngOnInit(): void {
    this.ticketId = Number(this.route.snapshot.paramMap.get('id'));
    this.loadAll();
    if (this.isStaff()) {
      this.users.list({ role: 'SupportAgent', isActive: true, pageSize: 100 }).subscribe({
        next: (r) => this.agents.set(r.items),
        error: () => {}
      });
    }
  }

  loadAll(): void {
    this.error.set('');
    this.tickets.getById(this.ticketId).subscribe({
      next: (t) => this.ticket.set(t),
      error: (err) => this.error.set(err?.error?.detail || 'Ticket not found or access denied.')
    });
    this.tickets.getComments(this.ticketId).subscribe({ next: (c) => this.comments.set(c), error: () => {} });
    this.tickets.getHistory(this.ticketId).subscribe({ next: (h) => this.history.set(h), error: () => {} });
    this.tickets.getAttachments(this.ticketId).subscribe({ next: (a) => this.attachments.set(a), error: () => {} });
  }

  setStatus(status: TicketStatus): void {
    const t = this.ticket();
    if (!t) return;
    this.tickets.changeStatus(t.id, status, t.rowVersion).subscribe({
      next: () => this.loadAll(),
      error: (e) => this.error.set(e?.error?.detail || 'Status change failed.')
    });
  }

  accept(): void {
    this.tickets.accept(this.ticketId).subscribe({ next: () => this.loadAll(), error: (e) => this.error.set(e?.error?.detail) });
  }

  reject(): void {
    this.tickets.reject(this.ticketId, 'Reassigning').subscribe({ next: () => this.loadAll(), error: (e) => this.error.set(e?.error?.detail) });
  }

  cancel(): void {
    this.tickets.cancel(this.ticketId, 'Cancelled by user').subscribe({ next: () => this.loadAll(), error: (e) => this.error.set(e?.error?.detail) });
  }

  reopen(): void {
    this.tickets.reopen(this.ticketId, 'Issue still persists').subscribe({ next: () => this.loadAll(), error: (e) => this.error.set(e?.error?.detail) });
  }

  postComment(): void {
    if (!this.commentText.trim()) return;
    this.tickets.addComment(this.ticketId, this.commentText, this.isInternalNote).subscribe({
      next: () => {
        this.commentText = '';
        this.isInternalNote = false;
        this.loadAll();
      },
      error: (e) => this.error.set(e?.error?.detail || 'Failed to add comment.')
    });
  }

  uploadFile(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.tickets.uploadAttachment(this.ticketId, file).subscribe({
      next: () => this.loadAll(),
      error: (e) => this.error.set(e?.error?.detail || 'File upload failed.')
    });
  }

  download(att: TicketAttachment): void {
    this.tickets.downloadAttachment(this.ticketId, att.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = att.originalFileName;
        a.click();
        URL.revokeObjectURL(url);
      }
    });
  }

  manualAssign(): void {
    this.tickets.assign(this.ticketId, this.selectedAgentId).subscribe({ next: () => this.loadAll() });
  }

  transfer(): void {
    this.tickets.transfer(this.ticketId, this.selectedAgentId).subscribe({ next: () => this.loadAll() });
  }

  linkParent(): void {
    if (!this.parentTicketIdInput) return;
    this.tickets.linkParent(this.ticketId, this.parentTicketIdInput).subscribe({
      next: () => this.loadAll(),
      error: (e) => this.error.set(e?.error?.detail || 'Failed to link parent ticket.')
    });
  }

  submitRating(): void {
    this.tickets.rate(this.ticketId, this.ratingScore, this.ratingFeedback).subscribe({ next: () => this.loadAll() });
  }

  pLabel(p: number): string { return PRIORITY_LABELS[p] ?? 'Medium'; }
  sLabel(s: number): string { return STATUS_LABELS[s] ?? 'Open'; }
}
