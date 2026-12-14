import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatIconModule } from '@angular/material/icon';
import { DashboardApiService, TicketApiService } from '../../core/services/api.services';
import { AuthService } from '../../core/services/auth.service';
import { EmployeeDashboard, PRIORITY_LABELS, STATUS_LABELS, TicketPriority, TicketStatus, TicketSummary } from '../../core/models/models';
import { SlaCountdownComponent } from '../../shared/components/sla-countdown.component';

@Component({
  selector: 'app-employee-dashboard',
  standalone: true,
  imports: [
    CommonModule, FormsModule, RouterLink,
    MatCardModule, MatButtonModule, MatTableModule, MatPaginatorModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatIconModule,
    SlaCountdownComponent
  ],
  template: `
    <div class="page-container dashboard-page">
      <div class="page-header">
        <div>
          <span class="dashboard-kicker">ResolveX service desk</span>
          <h1>Good {{ greeting() }}, {{ firstName() }}</h1>
          <p>Track requests, monitor SLA progress, and get help faster.</p>
        </div>
        <div class="header-actions">
          <button mat-stroked-button class="refresh-button" (click)="refreshDashboard()" [disabled]="loading()">
            <mat-icon [class.spinning]="loading()">refresh</mat-icon>
            Refresh
          </button>
          <a mat-flat-button class="primary-action" routerLink="/employee/create">
            <mat-icon>add</mat-icon>
            Create new ticket
          </a>
        </div>
      </div>

      @if (error()) {
        <div class="dashboard-error" role="alert">
          <mat-icon>error_outline</mat-icon>
          <span>{{ error() }}</span>
          <button mat-button (click)="refreshDashboard()">Try again</button>
        </div>
      }

      @if (stats()) {
        <div class="card-grid stats-grid">
          <div class="stat-card total">
            <span class="stat-icon"><mat-icon>confirmation_number</mat-icon></span>
            <div><div class="stat-label">Total tickets</div><div class="stat-value">{{ stats()!.totalTickets }}</div></div>
            <small>All requests</small>
          </div>
          <div class="stat-card open">
            <span class="stat-icon"><mat-icon>radio_button_checked</mat-icon></span>
            <div><div class="stat-label">Open / assigned</div><div class="stat-value">{{ stats()!.openTickets }}</div></div>
            <small>Waiting for action</small>
          </div>
          <div class="stat-card progress">
            <span class="stat-icon"><mat-icon>pending_actions</mat-icon></span>
            <div><div class="stat-label">In progress</div><div class="stat-value">{{ stats()!.inProgressTickets }}</div></div>
            <small>Currently active</small>
          </div>
          <div class="stat-card resolved">
            <span class="stat-icon"><mat-icon>task_alt</mat-icon></span>
            <div><div class="stat-label">Resolved</div><div class="stat-value">{{ stats()!.resolvedTickets }}</div></div>
            <small>Completed requests</small>
          </div>
        </div>
      }

      <mat-card class="tickets-card">
        <mat-card-content>
          <div class="table-heading">
            <div>
              <h2>My support tickets</h2>
              <p>View and manage your latest help desk requests.</p>
            </div>
            <span class="ticket-count">{{ totalCount() }} tickets</span>
          </div>

          <div class="filters">
            <mat-form-field appearance="outline" class="search-field">
              <mat-label>Search</mat-label>
              <mat-icon matPrefix>search</mat-icon>
              <input matInput [(ngModel)]="search" (keyup.enter)="loadTickets()" placeholder="Ticket number or title">
            </mat-form-field>

            <mat-form-field appearance="outline" class="status-field">
              <mat-label>Status</mat-label>
              <mat-select [(ngModel)]="statusFilter" (selectionChange)="loadTickets()">
                <mat-option [value]="null">All</mat-option>
                @for (entry of statusOptions; track entry.value) {
                  <mat-option [value]="entry.value">{{ entry.label }}</mat-option>
                }
              </mat-select>
            </mat-form-field>

            <button mat-flat-button class="filter-button" (click)="loadTickets()">
              <mat-icon>tune</mat-icon> Filter
            </button>
          </div>

          <table mat-table [dataSource]="tickets()" class="full-width">
            <ng-container matColumnDef="ticketNumber">
              <th mat-header-cell *matHeaderCellDef>Ticket #</th>
              <td mat-cell *matCellDef="let t"><a [routerLink]="['/tickets', t.id]">{{ t.ticketNumber }}</a></td>
            </ng-container>
            <ng-container matColumnDef="title">
              <th mat-header-cell *matHeaderCellDef>Title</th>
              <td mat-cell *matCellDef="let t">{{ t.title }}</td>
            </ng-container>
            <ng-container matColumnDef="category">
              <th mat-header-cell *matHeaderCellDef>Category</th>
              <td mat-cell *matCellDef="let t">{{ t.categoryName }}</td>
            </ng-container>
            <ng-container matColumnDef="priority">
              <th mat-header-cell *matHeaderCellDef>Priority</th>
              <td mat-cell *matCellDef="let t">
                <span class="badge" [class]="'badge-' + priorityLabel(t.priority).toLowerCase()">
                  {{ priorityLabel(t.priority) }}
                </span>
              </td>
            </ng-container>
            <ng-container matColumnDef="status">
              <th mat-header-cell *matHeaderCellDef>Status</th>
              <td mat-cell *matCellDef="let t">
                <span class="badge" [class]="'badge-' + statusLabel(t.status).toLowerCase()">
                  {{ statusLabel(t.status) }}
                </span>
              </td>
            </ng-container>
            <ng-container matColumnDef="sla">
              <th mat-header-cell *matHeaderCellDef>SLA</th>
              <td mat-cell *matCellDef="let t">
                <app-sla-countdown
                  [deadlineUtc]="t.resolutionDeadlineUtc"
                  [isBreached]="t.isSlaBreached"
                  [isPaused]="t.status === 3"
                  [isCompleted]="t.status === 4 || t.status === 5 || t.status === 7" />
              </td>
            </ng-container>
            <ng-container matColumnDef="assignedTo">
              <th mat-header-cell *matHeaderCellDef>Assigned To</th>
              <td mat-cell *matCellDef="let t">{{ t.assignedToName || 'Unassigned' }}</td>
            </ng-container>

            <tr mat-header-row *matHeaderRowDef="columns"></tr>
            <tr mat-row *matRowDef="let row; columns: columns;"></tr>
          </table>

          @if (!loading() && tickets().length === 0) {
            <div class="empty-state">
              <mat-icon>confirmation_number</mat-icon>
              <strong>No tickets found</strong>
              <span>Create a ticket or change your filters to see support requests.</span>
              <a mat-flat-button class="primary-action" routerLink="/employee/create">
                <mat-icon>add</mat-icon> Create ticket
              </a>
            </div>
          }

          <mat-paginator
            [length]="totalCount()"
            [pageSize]="pageSize"
            [pageIndex]="page - 1"
            [pageSizeOptions]="[10, 20, 50]"
            (page)="onPage($event)">
          </mat-paginator>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: [`
    :host { display: block; }
    .dashboard-page {
      --dash-bg: #f4f7fb; --dash-surface: #fff; --dash-text: #0f172a;
      --dash-muted: #64748b; --dash-border: #e2e8f0;
      max-width: 1460px; padding: 34px clamp(24px, 4vw, 54px) 48px;
      color: var(--dash-text);
    }
    :host-context(html[data-theme='dark']) .dashboard-page {
      --dash-bg: #080f1a; --dash-surface: #111827; --dash-text: #eef4ff;
      --dash-muted: #94a3b8; --dash-border: #263449;
    }
    .page-header { align-items: flex-end; margin-bottom: 30px; animation: fadeUp .45s ease both; }
    .dashboard-kicker {
      display: block; margin-bottom: 7px; color: #0b73ff;
      font-size: .72rem; font-weight: 700; letter-spacing: .14em; text-transform: uppercase;
    }
    .page-header h1 {
      margin: 0; font-size: clamp(30px, 3vw, 42px); line-height: 1.1;
      letter-spacing: -.035em; color: var(--dash-text);
    }
    .page-header p { margin: 9px 0 0; color: var(--dash-muted); font-size: .95rem; }
    .primary-action {
      height: 48px; padding: 0 20px; border-radius: 12px;
      background: #0b73ff !important; color: #fff !important;
      box-shadow: 0 10px 24px rgba(11,115,255,.22);
    }
    .header-actions { display: flex; gap: 10px; align-items: center; }
    .refresh-button {
      height: 48px; border-radius: 12px;
      color: var(--dash-muted) !important; border-color: var(--dash-border) !important;
    }
    .spinning { animation: spin .8s linear infinite; }
    .dashboard-error {
      display: flex; align-items: center; gap: 10px; margin-bottom: 22px;
      padding: 12px 14px; border: 1px solid #fecaca; border-radius: 12px;
      background: #fff1f2; color: #b91c1c;
    }
    .dashboard-error span { flex: 1; }
    .stats-grid {
      grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 18px; margin-bottom: 26px;
    }
    .stat-card {
      position: relative; display: grid; grid-template-columns: auto 1fr;
      gap: 14px; padding: 22px; overflow: hidden;
      background: var(--dash-surface); border: 1px solid var(--dash-border);
      border-radius: 16px; box-shadow: 0 8px 24px rgba(15,23,42,.055);
      animation: fadeUp .45s ease both;
      transition: transform .22s ease, box-shadow .22s ease, border-color .22s ease;
    }
    .stat-card:nth-child(2) { animation-delay: .06s; }
    .stat-card:nth-child(3) { animation-delay: .12s; }
    .stat-card:nth-child(4) { animation-delay: .18s; }
    .stat-card:hover { transform: translateY(-4px); box-shadow: 0 14px 34px rgba(15,23,42,.1); }
    .stat-icon {
      display: grid; place-items: center; width: 46px; height: 46px;
      border-radius: 14px; background: #e8f1ff; color: #0b73ff;
    }
    .stat-card.open .stat-icon { background: #e8f8f2; color: #0da66d; }
    .stat-card.progress .stat-icon { background: #fff4d9; color: #d78a00; }
    .stat-card.resolved .stat-icon { background: #eeeaff; color: #6c5ce7; }
    .stat-label { color: var(--dash-muted); font-size: .78rem; font-weight: 600; }
    .stat-value { color: var(--dash-text); font-size: 1.8rem; line-height: 1.15; font-weight: 750; }
    .stat-card small { grid-column: 1 / -1; color: var(--dash-muted); font-size: .72rem; }
    .tickets-card {
      background: var(--dash-surface); color: var(--dash-text);
      border: 1px solid var(--dash-border); border-radius: 18px;
      box-shadow: 0 10px 34px rgba(15,23,42,.06); animation: fadeUp .5s .16s ease both;
    }
    .table-heading {
      display: flex; justify-content: space-between; align-items: flex-start;
      gap: 20px; margin-bottom: 18px;
    }
    .table-heading h2 { margin: 0; font-size: 1.25rem; color: var(--dash-text); }
    .table-heading p { margin: 5px 0 0; color: var(--dash-muted); font-size: .82rem; }
    .ticket-count {
      padding: 6px 12px; border-radius: 99px; background: rgba(11,115,255,.1);
      color: #0b73ff; font-size: .75rem; font-weight: 700;
    }
    .empty-state {
      display: flex; flex-direction: column; align-items: center; gap: 8px;
      padding: 46px 20px; color: var(--dash-muted); text-align: center;
    }
    .empty-state mat-icon {
      width: 48px; height: 48px; font-size: 48px; color: #94a3b8;
    }
    .empty-state strong { color: var(--dash-text); font-size: 1.05rem; }
    .empty-state .primary-action { margin-top: 10px; }
    .filters { display: flex; gap: 12px; align-items: flex-start; margin-bottom: 10px; }
    .search-field { flex: 1; max-width: 430px; }
    .status-field { width: 180px; }
    .filter-button {
      height: 56px; margin-top: 0; border-radius: 10px;
      background: #0b73ff !important; color: #fff !important;
    }
    :host ::ng-deep .tickets-card .mat-mdc-text-field-wrapper {
      background: var(--dash-bg); border-radius: 10px;
    }
    :host ::ng-deep .tickets-card .mdc-notched-outline__leading,
    :host ::ng-deep .tickets-card .mdc-notched-outline__notch,
    :host ::ng-deep .tickets-card .mdc-notched-outline__trailing {
      border-color: var(--dash-border) !important;
    }
    :host ::ng-deep .tickets-card .mat-mdc-input-element,
    :host ::ng-deep .tickets-card .mat-mdc-select-value { color: var(--dash-text); }
    :host ::ng-deep .tickets-card .mat-mdc-table { background: transparent; }
    :host ::ng-deep .tickets-card .mat-mdc-header-cell { color: var(--dash-muted); }
    :host ::ng-deep .tickets-card .mat-mdc-cell { color: var(--dash-text); }
    :host ::ng-deep .tickets-card .mat-mdc-row {
      transition: background .18s ease;
    }
    :host ::ng-deep .tickets-card .mat-mdc-row:hover {
      background: rgba(11,115,255,.055);
    }
    @keyframes fadeUp {
      from { opacity: 0; transform: translateY(12px); }
      to { opacity: 1; transform: translateY(0); }
    }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (max-width: 1100px) { .stats-grid { grid-template-columns: repeat(2, 1fr); } }
    @media (max-width: 700px) {
      .dashboard-page { padding: 26px 18px 38px; }
      .page-header { align-items: flex-start; flex-direction: column; }
      .header-actions { width: 100%; }
      .header-actions .primary-action,
      .header-actions .refresh-button { flex: 1; }
      .stats-grid { grid-template-columns: 1fr; }
      .filters { flex-direction: column; }
      .search-field, .status-field, .filter-button { width: 100%; max-width: none; }
      .table-heading { flex-direction: column; }
    }
  `]
})
export class EmployeeDashboardComponent implements OnInit {
  private readonly dashboard = inject(DashboardApiService);
  private readonly ticketApi = inject(TicketApiService);
  private readonly auth = inject(AuthService);

  readonly stats = signal<EmployeeDashboard | null>(null);
  readonly tickets = signal<TicketSummary[]>([]);
  readonly totalCount = signal(0);
  readonly loading = signal(false);
  readonly error = signal('');

  firstName(): string {
    return this.auth.currentUser()?.fullName?.split(/\s+/)[0] ?? 'there';
  }

  greeting(): string {
    const hour = new Date().getHours();
    if (hour < 12) return 'morning';
    if (hour < 18) return 'afternoon';
    return 'evening';
  }

  columns = ['ticketNumber', 'title', 'category', 'priority', 'status', 'sla', 'assignedTo'];
  search = '';
  statusFilter: TicketStatus | null = null;
  page = 1;
  pageSize = 10;

  statusOptions = Object.entries(STATUS_LABELS).map(([k, v]) => ({ value: Number(k), label: v }));

  ngOnInit(): void {
    this.refreshDashboard();
    this.loadTickets();
  }

  refreshDashboard(): void {
    this.loading.set(true);
    this.error.set('');
    this.dashboard.getEmployee().subscribe({
      next: (apiStats) => {
        this.stats.set(apiStats);
        this.loadLiveTicketStats();
      },
      error: () => {
        this.loadLiveTicketStats();
      }
    });
  }

  private loadLiveTicketStats(): void {
    this.ticketApi.list({ page: 1, pageSize: 100 }).subscribe({
      next: (res) => {
        this.totalCount.set(res.totalCount);
        const apiStats = this.stats();
        if (!apiStats || apiStats.totalTickets === 0) {
          this.stats.set(this.calculateStats(res.items, res.totalCount));
        } else if (res.totalCount > 0) {
          this.stats.set({ ...apiStats, totalTickets: res.totalCount });
        }
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.error.set('Dashboard could not be refreshed. Please try again.');
      }
    });
  }

  private calculateStats(items: TicketSummary[], totalCount: number): EmployeeDashboard {
    const open = items.filter((t) =>
      t.status === TicketStatus.Open ||
      t.status === TicketStatus.Assigned ||
      t.status === TicketStatus.Reopened
    ).length;
    const inProgress = items.filter((t) =>
      t.status === TicketStatus.InProgress ||
      t.status === TicketStatus.Pending
    ).length;
    const resolved = items.filter((t) => t.status === TicketStatus.Resolved).length;
    const closed = items.filter((t) => t.status === TicketStatus.Closed).length;

    return {
      totalTickets: totalCount,
      openTickets: open,
      inProgressTickets: inProgress,
      resolvedTickets: resolved,
      closedTickets: closed
    };
  }

  loadTickets(): void {
    this.ticketApi.list({
      search: this.search,
      status: this.statusFilter,
      page: this.page,
      pageSize: this.pageSize
    }).subscribe({
      next: (res) => {
        this.tickets.set(res.items);
        this.totalCount.set(res.totalCount);
        if (res.totalCount > 0 && this.stats()?.totalTickets === 0) {
          this.stats.set(this.calculateStats(res.items, res.totalCount));
        }
      },
      error: () => {
        this.error.set('Tickets could not be loaded. Please try again.');
      }
    });
  }

  onPage(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadTickets();
  }

  priorityLabel(p: TicketPriority): string { return PRIORITY_LABELS[p] ?? 'Medium'; }
  statusLabel(s: TicketStatus): string { return STATUS_LABELS[s] ?? 'Open'; }
}
