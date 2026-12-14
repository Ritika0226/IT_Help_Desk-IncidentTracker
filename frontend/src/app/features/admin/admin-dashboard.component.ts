import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { BaseChartDirective } from 'ng2-charts';
import { ChartData } from 'chart.js';
import { DashboardApiService } from '../../core/services/api.services';
import { AdminDashboard } from '../../core/models/models';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, MatCardModule, MatButtonModule, MatIconModule, MatTableModule, BaseChartDirective],
  template: `
    <div class="page-container">
      <div class="page-header">
        <h1>Operations Analytics & Reports</h1>
        <div class="flex-row">
          <button mat-stroked-button color="primary" (click)="exportExcel()">
            <mat-icon>table_view</mat-icon> Export Excel
          </button>
          <button mat-flat-button color="primary" (click)="exportPdf()">
            <mat-icon>picture_as_pdf</mat-icon> Export PDF
          </button>
        </div>
      </div>

      @if (data(); as d) {
        <div class="card-grid">
          <div class="stat-card"><div class="stat-label">Total Tickets</div><div class="stat-value">{{ d.totalTickets }}</div></div>
          <div class="stat-card"><div class="stat-label">Open / Active</div><div class="stat-value">{{ d.openTickets }}</div></div>
          <div class="stat-card"><div class="stat-label">SLA Compliance</div><div class="stat-value">{{ d.slaCompliancePercent }}%</div></div>
          <div class="stat-card"><div class="stat-label">SLA Breaches</div><div class="stat-value">{{ d.breachedTickets }}</div></div>
          <div class="stat-card"><div class="stat-label">Avg First Response</div><div class="stat-value">{{ d.averageFirstResponseMinutes }}m</div></div>
          <div class="stat-card"><div class="stat-label">Avg Resolution</div><div class="stat-value">{{ d.averageResolutionHours }}h</div></div>
        </div>

        <div class="charts-grid mb-16">
          <mat-card>
            <mat-card-header><mat-card-title>Tickets by Status</mat-card-title></mat-card-header>
            <mat-card-content><canvas baseChart [data]="statusChart()" type="pie"></canvas></mat-card-content>
          </mat-card>
          <mat-card>
            <mat-card-header><mat-card-title>Tickets by Category</mat-card-title></mat-card-header>
            <mat-card-content><canvas baseChart [data]="categoryChart()" type="bar"></canvas></mat-card-content>
          </mat-card>
          <mat-card>
            <mat-card-header><mat-card-title>6-Month Ticket Trend</mat-card-title></mat-card-header>
            <mat-card-content><canvas baseChart [data]="trendChart()" type="line"></canvas></mat-card-content>
          </mat-card>
        </div>

        <mat-card>
          <mat-card-header><mat-card-title>Agent Workload & Performance</mat-card-title></mat-card-header>
          <mat-card-content>
            <table mat-table [dataSource]="d.agentWorkload" class="full-width">
              <ng-container matColumnDef="agentName">
                <th mat-header-cell *matHeaderCellDef>Agent</th>
                <td mat-cell *matCellDef="let a">{{ a.agentName }}</td>
              </ng-container>
              <ng-container matColumnDef="activeCount">
                <th mat-header-cell *matHeaderCellDef>Active Tickets</th>
                <td mat-cell *matCellDef="let a">{{ a.activeCount }}</td>
              </ng-container>
              <ng-container matColumnDef="resolvedCount">
                <th mat-header-cell *matHeaderCellDef>Resolved</th>
                <td mat-cell *matCellDef="let a">{{ a.resolvedCount }}</td>
              </ng-container>
              <ng-container matColumnDef="breachedCount">
                <th mat-header-cell *matHeaderCellDef>SLA Breached</th>
                <td mat-cell *matCellDef="let a">{{ a.breachedCount }}</td>
              </ng-container>
              <tr mat-header-row *matHeaderRowDef="workloadCols"></tr>
              <tr mat-row *matRowDef="let row; columns: workloadCols;"></tr>
            </table>
          </mat-card-content>
        </mat-card>
      }
    </div>
  `,
  styles: [`
    .charts-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 16px; }
  `]
})
export class AdminDashboardComponent implements OnInit {
  private readonly dashboard = inject(DashboardApiService);

  readonly data = signal<AdminDashboard | null>(null);
  readonly statusChart = signal<ChartData<'pie'>>({ labels: [], datasets: [] });
  readonly categoryChart = signal<ChartData<'bar'>>({ labels: [], datasets: [] });
  readonly trendChart = signal<ChartData<'line'>>({ labels: [], datasets: [] });

  workloadCols = ['agentName', 'activeCount', 'resolvedCount', 'breachedCount'];

  ngOnInit(): void {
    this.dashboard.getAdmin().subscribe({
      next: (res) => {
        this.data.set(res);
        this.statusChart.set({
          labels: res.byStatus.map((x) => x.label),
          datasets: [{ data: res.byStatus.map((x) => x.count) }]
        });
        this.categoryChart.set({
          labels: res.byCategory.map((x) => x.label),
          datasets: [{ label: 'Tickets', data: res.byCategory.map((x) => x.count) }]
        });
        this.trendChart.set({
          labels: res.monthlyTrend.map((m) => m.month),
          datasets: [
            { label: 'Created', data: res.monthlyTrend.map((m) => m.createdCount) },
            { label: 'Resolved', data: res.monthlyTrend.map((m) => m.resolvedCount) }
          ]
        });
      }
    });
  }

  exportExcel(): void {
    this.dashboard.exportExcel().subscribe({
      next: (blob) => this.saveBlob(blob, 'tickets-report.xlsx')
    });
  }

  exportPdf(): void {
    this.dashboard.exportPdf().subscribe({
      next: (blob) => this.saveBlob(blob, 'tickets-report.pdf')
    });
  }

  private saveBlob(blob: Blob, filename: string): void {
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    a.click();
    URL.revokeObjectURL(url);
  }
}
