import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { AuditLogApiService } from '../../core/services/api.services';
import { AuditLogEntry } from '../../core/models/models';

@Component({
  selector: 'app-audit-logs',
  standalone: true,
  imports: [CommonModule, FormsModule, MatCardModule, MatTableModule, MatPaginatorModule, MatFormFieldModule, MatSelectModule],
  template: `
    <div class="page-container">
      <div class="page-header"><h1>Read-Only Audit Log</h1></div>
      <mat-card>
        <mat-card-content>
          <mat-form-field appearance="outline" class="mb-16">
            <mat-label>Entity Type</mat-label>
            <mat-select [(ngModel)]="entityType" (selectionChange)="load()">
              <mat-option value="">All</mat-option>
              <mat-option value="Ticket">Ticket</mat-option>
              <mat-option value="ApplicationUser">ApplicationUser</mat-option>
              <mat-option value="SlaPolicy">SlaPolicy</mat-option>
            </mat-select>
          </mat-form-field>

          <table mat-table [dataSource]="logs()" class="full-width">
            <ng-container matColumnDef="timestamp">
              <th mat-header-cell *matHeaderCellDef>Timestamp (UTC)</th>
              <td mat-cell *matCellDef="let l">{{ l.timestampUtc | date:'medium' }}</td>
            </ng-container>
            <ng-container matColumnDef="action">
              <th mat-header-cell *matHeaderCellDef>Action</th>
              <td mat-cell *matCellDef="let l">{{ l.action }}</td>
            </ng-container>
            <ng-container matColumnDef="entity">
              <th mat-header-cell *matHeaderCellDef>Entity</th>
              <td mat-cell *matCellDef="let l">{{ l.entityType }} #{{ l.entityId }}</td>
            </ng-container>
            <ng-container matColumnDef="user">
              <th mat-header-cell *matHeaderCellDef>Actor ID</th>
              <td mat-cell *matCellDef="let l">{{ l.userId || 'System' }}</td>
            </ng-container>
            <ng-container matColumnDef="changes">
              <th mat-header-cell *matHeaderCellDef>Changes</th>
              <td mat-cell *matCellDef="let l">
                <div class="json-cell">{{ l.newValue || l.oldValue }}</div>
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="cols"></tr>
            <tr mat-row *matRowDef="let row; columns: cols;"></tr>
          </table>

          <mat-paginator [length]="total()" [pageSize]="pageSize" [pageIndex]="page - 1" (page)="onPage($event)"></mat-paginator>
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: [`.json-cell { max-width: 420px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; font-size: 0.8rem; color: #475569; }`]
})
export class AuditLogsComponent implements OnInit {
  private readonly audit = inject(AuditLogApiService);

  readonly logs = signal<AuditLogEntry[]>([]);
  readonly total = signal(0);
  cols = ['timestamp', 'action', 'entity', 'user', 'changes'];
  entityType = '';
  page = 1;
  pageSize = 25;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.audit.list(this.page, this.pageSize, this.entityType || undefined).subscribe({
      next: (r) => {
        this.logs.set(r.items);
        this.total.set(r.totalCount);
      }
    });
  }

  onPage(e: PageEvent): void {
    this.page = e.pageIndex + 1;
    this.pageSize = e.pageSize;
    this.load();
  }
}
