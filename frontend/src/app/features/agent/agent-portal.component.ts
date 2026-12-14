import { Component, OnInit, effect, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { DashboardApiService, TicketApiService, UserApiService } from '../../core/services/api.services';
import { AuthService } from '../../core/services/auth.service';
import { SignalRService } from '../../core/services/signalr.service';
import { AgentDashboard, PRIORITY_LABELS, STATUS_LABELS, TicketPriority, TicketStatus, TicketSummary } from '../../core/models/models';
import { SlaCountdownComponent } from '../../shared/components/sla-countdown.component';

@Component({
  selector: 'app-agent-portal',
  standalone: true,
  imports: [
    CommonModule, FormsModule, RouterLink,
    MatCardModule, MatButtonModule, MatTabsModule, MatTableModule, MatSlideToggleModule,
    MatIconModule, MatFormFieldModule, MatInputModule,
    SlaCountdownComponent
  ],
  template: `
    <div class="page-container agent-page">
      <div class="page-header">
        <div>
          <span class="kicker">ResolveX agent desk</span>
          <h1>Good {{ greeting() }}, {{ firstName() }}</h1>
          <p>Manage assigned work, accept new requests, and close issues quickly.</p>
        </div>
        <div class="availability-card">
          <span class="availability-dot" [class.offline]="!isAvailable()"></span>
          <div>
            <strong>{{ isAvailable() ? 'Available' : 'Unavailable' }}</strong>
            <small>Auto-assignment</small>
          </div>
          <mat-slide-toggle [checked]="isAvailable()" (change)="toggleAvailability($event.checked)"
                            aria-label="Toggle auto-assignment availability"></mat-slide-toggle>
        </div>
      </div>

      @if (stats()) {
        <div class="card-grid stats-grid">
          <div class="stat-card blue">
            <mat-icon>assignment_ind</mat-icon>
            <div><span>Active assigned</span><strong>{{ stats()!.assignedActiveCount }}</strong></div>
          </div>
          <div class="stat-card red">
            <mat-icon>timer_off</mat-icon>
            <div><span>Overdue SLA</span><strong>{{ stats()!.overdueCount }}</strong></div>
          </div>
          <div class="stat-card orange">
            <mat-icon>priority_high</mat-icon>
            <div><span>Critical</span><strong>{{ stats()!.criticalAssignedCount }}</strong></div>
          </div>
          <div class="stat-card purple">
            <mat-icon>inbox</mat-icon>
            <div><span>Unassigned</span><strong>{{ stats()!.unassignedQueueCount }}</strong></div>
          </div>
          <div class="stat-card green">
            <mat-icon>task_alt</mat-icon>
            <div><span>Resolved by me</span><strong>{{ stats()!.resolvedByMeCount }}</strong></div>
          </div>
          <div class="stat-card slate">
            <mat-icon>schedule</mat-icon>
            <div><span>Avg resolution</span><strong>{{ stats()!.averageResolutionHours }}h</strong></div>
          </div>
        </div>
      }

      @if (error()) {
        <div class="alert-error" role="alert">
          <mat-icon>error_outline</mat-icon><span>{{ error() }}</span>
          <button mat-button (click)="loadAll()">Try again</button>
        </div>
      }

      <mat-card class="work-card">
        <mat-tab-group>
          <mat-tab>
            <ng-template mat-tab-label>
              <mat-icon>assignment</mat-icon>
              My assigned
              <span class="tab-count">{{ assignedTickets().length }}</span>
            </ng-template>
            <div class="tab-pad">
              <div class="tab-head">
                <div><h2>Assigned to you</h2><p>Accept, work on, and resolve your active tickets.</p></div>
                <button mat-stroked-button (click)="loadAll()"><mat-icon>refresh</mat-icon> Refresh</button>
              </div>
              <table mat-table [dataSource]="assignedTickets()" class="full-width">
                <ng-container matColumnDef="ticketNumber">
                  <th mat-header-cell *matHeaderCellDef>Ticket #</th>
                  <td mat-cell *matCellDef="let t"><a [routerLink]="['/tickets', t.id]">{{ t.ticketNumber }}</a></td>
                </ng-container>
                <ng-container matColumnDef="title">
                  <th mat-header-cell *matHeaderCellDef>Title</th>
                  <td mat-cell *matCellDef="let t">{{ t.title }}</td>
                </ng-container>
                <ng-container matColumnDef="priority">
                  <th mat-header-cell *matHeaderCellDef>Priority</th>
                  <td mat-cell *matCellDef="let t"><span class="badge" [class]="'badge-' + pLabel(t.priority).toLowerCase()">{{ pLabel(t.priority) }}</span></td>
                </ng-container>
                <ng-container matColumnDef="status">
                  <th mat-header-cell *matHeaderCellDef>Status</th>
                  <td mat-cell *matCellDef="let t"><span class="badge" [class]="'badge-' + sLabel(t.status).toLowerCase()">{{ sLabel(t.status) }}</span></td>
                </ng-container>
                <ng-container matColumnDef="sla">
                  <th mat-header-cell *matHeaderCellDef>SLA Countdown</th>
                  <td mat-cell *matCellDef="let t">
                    <app-sla-countdown [deadlineUtc]="t.resolutionDeadlineUtc" [isBreached]="t.isSlaBreached" [isPaused]="t.status === 3" />
                  </td>
                </ng-container>
                <ng-container matColumnDef="actions">
                  <th mat-header-cell *matHeaderCellDef>Actions</th>
                  <td mat-cell *matCellDef="let t">
                    @if (t.status === 1) {
                      <button mat-flat-button class="accept-btn" (click)="accept(t.id)">Accept</button>
                      <button mat-flat-button class="resolve-btn" (click)="openResolve(t)">Resolve</button>
                      <button mat-button color="warn" (click)="reject(t.id)">Reject</button>
                    } @else if (t.status === 2) {
                      <button mat-stroked-button (click)="setPending(t)">Set Pending</button>
                      <button mat-flat-button class="resolve-btn" (click)="openResolve(t)">Resolve</button>
                      <a mat-button [routerLink]="['/tickets', t.id]">Open</a>
                    } @else if (t.status === 3) {
                      <button mat-flat-button class="accept-btn" (click)="resume(t)">Resume Work</button>
                      <a mat-button [routerLink]="['/tickets', t.id]">Open</a>
                    } @else {
                      <a mat-button [routerLink]="['/tickets', t.id]">Open</a>
                    }
                  </td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="columns"></tr>
                <tr mat-row *matRowDef="let row; columns: columns;"></tr>
              </table>
              @if (assignedTickets().length === 0) {
                <div class="empty-state">
                  <mat-icon>assignment_turned_in</mat-icon>
                  <strong>No assigned tickets</strong>
                  <span>New assigned work will appear here.</span>
                </div>
              }
            </div>
          </mat-tab>

          <mat-tab>
            <ng-template mat-tab-label>
              <mat-icon>inbox</mat-icon>
              Unassigned queue
              <span class="tab-count">{{ unassignedTickets().length }}</span>
            </ng-template>
            <div class="tab-pad">
              <div class="tab-head">
                <div><h2>Unassigned queue</h2><p>Review waiting tickets and open the details to take action.</p></div>
              </div>
              <table mat-table [dataSource]="unassignedTickets()" class="full-width">
                <ng-container matColumnDef="ticketNumber">
                  <th mat-header-cell *matHeaderCellDef>Ticket #</th>
                  <td mat-cell *matCellDef="let t"><a [routerLink]="['/tickets', t.id]">{{ t.ticketNumber }}</a></td>
                </ng-container>
                <ng-container matColumnDef="title">
                  <th mat-header-cell *matHeaderCellDef>Title</th>
                  <td mat-cell *matCellDef="let t">{{ t.title }}</td>
                </ng-container>
                <ng-container matColumnDef="priority">
                  <th mat-header-cell *matHeaderCellDef>Priority</th>
                  <td mat-cell *matCellDef="let t"><span class="badge" [class]="'badge-' + pLabel(t.priority).toLowerCase()">{{ pLabel(t.priority) }}</span></td>
                </ng-container>
                <ng-container matColumnDef="status">
                  <th mat-header-cell *matHeaderCellDef>Status</th>
                  <td mat-cell *matCellDef="let t">{{ sLabel(t.status) }}</td>
                </ng-container>
                <ng-container matColumnDef="sla">
                  <th mat-header-cell *matHeaderCellDef>SLA</th>
                  <td mat-cell *matCellDef="let t"><app-sla-countdown [deadlineUtc]="t.resolutionDeadlineUtc" [isBreached]="t.isSlaBreached" /></td>
                </ng-container>
                <ng-container matColumnDef="actions">
                  <th mat-header-cell *matHeaderCellDef>Open</th>
                  <td mat-cell *matCellDef="let t"><a mat-button [routerLink]="['/tickets', t.id]">View</a></td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="columns"></tr>
                <tr mat-row *matRowDef="let row; columns: columns;"></tr>
              </table>
              @if (unassignedTickets().length === 0) {
                <div class="empty-state">
                  <mat-icon>done_all</mat-icon>
                  <strong>Queue is clear</strong>
                  <span>There are no unassigned tickets right now.</span>
                </div>
              }
            </div>
          </mat-tab>
        </mat-tab-group>
      </mat-card>

      @if (resolveTarget()) {
        <div class="resolve-overlay" (click)="closeResolve()">
          <div class="resolve-dialog" (click)="$event.stopPropagation()">
            <div class="resolve-head">
              <div>
                <span>Resolve ticket</span>
                <h2>{{ resolveTarget()!.ticketNumber }}</h2>
              </div>
              <button mat-icon-button (click)="closeResolve()" aria-label="Close"><mat-icon>close</mat-icon></button>
            </div>
            <p>Tell the employee what was fixed. They will receive a notification immediately.</p>
            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Resolution note</mat-label>
              <textarea matInput rows="4" [(ngModel)]="resolveReason"
                        placeholder="Describe the fix or next steps..."></textarea>
            </mat-form-field>
            <div class="resolve-actions">
              <button mat-button (click)="closeResolve()">Cancel</button>
              <button mat-flat-button class="resolve-btn" (click)="resolveTicket()"
                      [disabled]="working() || !resolveReason.trim()">
                <mat-icon>task_alt</mat-icon>
                {{ working() ? 'Resolving...' : 'Mark as resolved' }}
              </button>
            </div>
          </div>
        </div>
      }
    </div>
  `,
  styles: [`
    .agent-page { --panel:#fff; --text:#0f172a; --muted:#64748b; --border:#e2e8f0; max-width:1460px; }
    :host-context(html[data-theme='dark']) .agent-page { --panel:#111827; --text:#eef4ff; --muted:#94a3b8; --border:#263449; }
    .page-header { align-items:flex-end; margin-bottom:28px; }
    .kicker { display:block; color:#0b73ff; font-size:.72rem; font-weight:700; letter-spacing:.14em; text-transform:uppercase; }
    .page-header h1 { margin:7px 0 0; font-size:clamp(30px,3vw,42px); color:var(--text); }
    .page-header p { margin:8px 0 0; color:var(--muted); }
    .availability-card {
      display:flex; align-items:center; gap:12px; padding:12px 14px;
      border:1px solid var(--border); border-radius:14px; background:var(--panel);
    }
    .availability-card div { display:flex; flex-direction:column; min-width:92px; }
    .availability-card strong { color:var(--text); font-size:.86rem; }
    .availability-card small { color:var(--muted); font-size:.72rem; }
    .availability-dot { width:10px; height:10px; border-radius:50%; background:#10b981; box-shadow:0 0 0 5px rgba(16,185,129,.12); }
    .availability-dot.offline { background:#94a3b8; box-shadow:0 0 0 5px rgba(148,163,184,.12); }
    .stats-grid { grid-template-columns:repeat(6,minmax(0,1fr)); gap:14px; }
    .stat-card {
      display:flex; align-items:center; gap:12px; padding:18px;
      background:var(--panel); border:1px solid var(--border); border-radius:14px;
      box-shadow:0 8px 24px rgba(15,23,42,.05);
    }
    .stat-card mat-icon { width:38px; height:38px; padding:8px; border-radius:11px; box-sizing:border-box; }
    .stat-card div { display:flex; flex-direction:column; }
    .stat-card span { color:var(--muted); font-size:.72rem; }
    .stat-card strong { color:var(--text); font-size:1.45rem; }
    .stat-card.blue mat-icon { background:#e8f1ff; color:#0b73ff; }
    .stat-card.red mat-icon { background:#feeceb; color:#dc2626; }
    .stat-card.orange mat-icon { background:#fff3dc; color:#d97706; }
    .stat-card.purple mat-icon { background:#eeeaff; color:#6d5ce7; }
    .stat-card.green mat-icon { background:#e7f8ef; color:#059669; }
    .stat-card.slate mat-icon { background:#edf2f7; color:#475569; }
    .work-card { background:var(--panel); border:1px solid var(--border); border-radius:18px; overflow:hidden; }
    .tab-pad { padding:22px; }
    .tab-head { display:flex; justify-content:space-between; align-items:flex-start; margin-bottom:16px; }
    .tab-head h2 { margin:0; color:var(--text); font-size:1.22rem; }
    .tab-head p { margin:5px 0 0; color:var(--muted); font-size:.82rem; }
    .tab-count { margin-left:7px; padding:2px 8px; border-radius:99px; background:#e8f1ff; color:#0b73ff; font-size:.72rem; }
    .accept-btn, .resolve-btn { background:#0b73ff !important; color:#fff !important; border-radius:9px; }
    .resolve-btn { background:#059669 !important; }
    .empty-state { display:flex; flex-direction:column; align-items:center; gap:7px; padding:44px 20px; color:var(--muted); }
    .empty-state mat-icon { width:44px; height:44px; font-size:44px; color:#94a3b8; }
    .empty-state strong { color:var(--text); }
    .alert-error {
      display:flex; align-items:center; gap:10px; margin-bottom:18px; padding:12px 14px;
      border-radius:12px; background:#feeceb; color:#c3312d;
    }
    .alert-error span { flex:1; }
    .resolve-overlay {
      position:fixed; inset:0; z-index:1000; display:grid; place-items:center;
      padding:20px; background:rgba(3,10,20,.65); backdrop-filter:blur(5px);
    }
    .resolve-dialog {
      width:min(100%,520px); padding:24px; border-radius:18px;
      background:var(--panel); color:var(--text); box-shadow:0 24px 80px rgba(0,0,0,.35);
    }
    .resolve-head { display:flex; justify-content:space-between; align-items:flex-start; }
    .resolve-head span { color:#0b73ff; font-size:.72rem; font-weight:700; text-transform:uppercase; }
    .resolve-head h2 { margin:4px 0 0; }
    .resolve-dialog p { color:var(--muted); font-size:.88rem; }
    .resolve-actions { display:flex; justify-content:flex-end; gap:10px; }
    @media(max-width:1100px) { .stats-grid { grid-template-columns:repeat(3,1fr); } }
    @media(max-width:700px) {
      .agent-page { padding:24px 18px; }
      .page-header { align-items:flex-start; flex-direction:column; }
      .availability-card { width:100%; }
      .stats-grid { grid-template-columns:1fr 1fr; }
      .tab-pad { padding:16px; }
      .tab-head { flex-direction:column; gap:12px; }
    }
  `]
})
export class AgentPortalComponent implements OnInit {
  private readonly dashboard = inject(DashboardApiService);
  private readonly tickets = inject(TicketApiService);
  private readonly users = inject(UserApiService);
  private readonly auth = inject(AuthService);
  private readonly signalR = inject(SignalRService);

  readonly stats = signal<AgentDashboard | null>(null);
  readonly assignedTickets = signal<TicketSummary[]>([]);
  readonly unassignedTickets = signal<TicketSummary[]>([]);
  readonly isAvailable = signal(true);
  readonly error = signal('');
  readonly working = signal(false);
  readonly resolveTarget = signal<TicketSummary | null>(null);
  resolveReason = '';

  private readonly ticketChangeEffect = effect(() => {
    if (this.signalR.ticketChanged() > 0) {
      this.loadAll();
    }
  });

  columns = ['ticketNumber', 'title', 'priority', 'status', 'sla', 'actions'];

  ngOnInit(): void {
    this.loadAll();
    const myId = this.auth.currentUser()?.userId;
    if (myId) {
      this.users.getById(myId).subscribe({
        next: (u) => this.isAvailable.set(u.isAvailable),
        error: () => {}
      });
    }
  }

  loadAll(): void {
    this.error.set('');
    const myId = this.auth.currentUser()?.userId;
    this.dashboard.getAgent().subscribe({ next: (s) => this.stats.set(s) });
    if (myId) {
      this.tickets.list({ assignedToId: myId, activeOnly: true, pageSize: 50 }).subscribe({
        next: (r) => this.assignedTickets.set(r.items),
        error: () => this.error.set('Assigned tickets could not be loaded.')
      });
    }
    this.tickets.list({
      unassignedOnly: true,
      status: TicketStatus.Open,
      pageSize: 50
    }).subscribe({
      next: (r) => this.unassignedTickets.set(r.items),
      error: () => this.error.set('Unassigned queue could not be loaded.')
    });
  }

  toggleAvailability(value: boolean): void {
    this.isAvailable.set(value);
    this.users.updateMyAvailability(value).subscribe();
  }

  accept(id: number): void {
    this.error.set('');
    this.tickets.accept(id).subscribe({
      next: () => this.loadAll(),
      error: (e) => this.error.set(e?.error?.detail || 'Ticket could not be accepted.')
    });
  }

  reject(id: number): void {
    this.error.set('');
    this.tickets.reject(id, 'Unavailable to handle').subscribe({
      next: () => this.loadAll(),
      error: (e) => this.error.set(e?.error?.detail || 'Ticket could not be rejected.')
    });
  }

  setPending(ticket: TicketSummary): void {
    this.changeStatus(ticket, TicketStatus.Pending, 'Waiting for employee or external input');
  }

  resume(ticket: TicketSummary): void {
    this.changeStatus(ticket, TicketStatus.InProgress, 'Work resumed');
  }

  private changeStatus(ticket: TicketSummary, status: TicketStatus, reason: string): void {
    this.error.set('');
    this.tickets.changeStatus(ticket.id, status, ticket.rowVersion, reason).subscribe({
      next: () => this.loadAll(),
      error: (e) => this.error.set(e?.error?.detail || 'Ticket status could not be updated.')
    });
  }

  openResolve(ticket: TicketSummary): void {
    this.resolveTarget.set(ticket);
    this.resolveReason = '';
  }

  closeResolve(): void {
    if (this.working()) return;
    this.resolveTarget.set(null);
    this.resolveReason = '';
  }

  resolveTicket(): void {
    const ticket = this.resolveTarget();
    if (!ticket || !this.resolveReason.trim()) return;
    this.working.set(true);
    this.error.set('');
    this.tickets.changeStatus(ticket.id, TicketStatus.Resolved, ticket.rowVersion, this.resolveReason.trim()).subscribe({
      next: () => {
        this.working.set(false);
        this.resolveTarget.set(null);
        this.resolveReason = '';
        this.loadAll();
      },
      error: (e) => {
        this.working.set(false);
        this.error.set(e?.error?.detail || 'Ticket could not be resolved.');
      }
    });
  }

  firstName(): string {
    return this.auth.currentUser()?.fullName?.split(/\s+/)[0] ?? 'Agent';
  }

  greeting(): string {
    const hour = new Date().getHours();
    return hour < 12 ? 'morning' : hour < 18 ? 'afternoon' : 'evening';
  }

  pLabel(p: TicketPriority): string { return PRIORITY_LABELS[p] ?? 'Medium'; }
  sLabel(s: TicketStatus): string { return STATUS_LABELS[s] ?? 'Open'; }
}
