import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { LookupApiService } from '../../core/services/api.services';
import { Category, Department, Holiday, PRIORITY_LABELS, SlaPolicy } from '../../core/models/models';

@Component({
  selector: 'app-settings-management',
  standalone: true,
  imports: [CommonModule, FormsModule, MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    <div class="page-container">
      <div class="page-header"><h1>Departments, Categories, SLA & Holidays</h1></div>

      <div class="settings-grid">
        <mat-card>
          <mat-card-header><mat-card-title>SLA Policies (Business Minutes)</mat-card-title></mat-card-header>
          <mat-card-content>
            @for (p of policies(); track p.id) {
              <div class="sla-row">
                <strong>{{ pLabel(p.priority) }}</strong>
                <mat-form-field appearance="outline"><mat-label>Response (min)</mat-label><input matInput type="number" [(ngModel)]="p.responseTimeMinutes"></mat-form-field>
                <mat-form-field appearance="outline"><mat-label>Resolution (min)</mat-label><input matInput type="number" [(ngModel)]="p.resolutionTimeMinutes"></mat-form-field>
                <button mat-stroked-button color="primary" (click)="saveSla(p)">Save</button>
              </div>
            }
          </mat-card-content>
        </mat-card>

        <mat-card>
          <mat-card-header><mat-card-title>Holidays</mat-card-title></mat-card-header>
          <mat-card-content>
            <div class="flex-row mb-16">
              <mat-form-field appearance="outline"><mat-label>Name</mat-label><input matInput [(ngModel)]="holidayName"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Date</mat-label><input matInput type="date" [(ngModel)]="holidayDate"></mat-form-field>
              <button mat-flat-button color="primary" (click)="addHoliday()">Add</button>
            </div>
            @for (h of holidays(); track h.id) {
              <div class="list-row">
                <span>{{ h.date }} — {{ h.name }}</span>
                <button mat-button color="warn" (click)="removeHoliday(h.id)">Delete</button>
              </div>
            }
          </mat-card-content>
        </mat-card>

        <mat-card>
          <mat-card-header><mat-card-title>Departments</mat-card-title></mat-card-header>
          <mat-card-content>
            <div class="flex-row mb-16">
              <mat-form-field appearance="outline"><mat-label>Department Name</mat-label><input matInput [(ngModel)]="deptName"></mat-form-field>
              <button mat-flat-button color="primary" (click)="addDepartment()">Add</button>
            </div>
            @for (d of departments(); track d.id) {
              <div class="list-row"><span>{{ d.name }}</span></div>
            }
          </mat-card-content>
        </mat-card>

        <mat-card>
          <mat-card-header><mat-card-title>Categories</mat-card-title></mat-card-header>
          <mat-card-content>
            <div class="flex-row mb-16">
              <mat-form-field appearance="outline"><mat-label>Category Name</mat-label><input matInput [(ngModel)]="catName"></mat-form-field>
              <button mat-flat-button color="primary" (click)="addCategory()">Add</button>
            </div>
            @for (c of categories(); track c.id) {
              <div class="list-row"><span>{{ c.name }} ({{ c.subCategories.length }} subcategories)</span></div>
            }
          </mat-card-content>
        </mat-card>
      </div>
    </div>
  `,
  styles: [`
    .settings-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(420px, 1fr)); gap: 16px; }
    .sla-row { display: flex; align-items: center; gap: 10px; margin-bottom: 8px; }
    .sla-row strong { min-width: 75px; }
    .list-row { display: flex; justify-content: space-between; align-items: center; padding: 6px 0; border-bottom: 1px solid #e2e8f0; }
  `]
})
export class SettingsManagementComponent implements OnInit {
  private readonly lookups = inject(LookupApiService);

  readonly policies = signal<SlaPolicy[]>([]);
  readonly holidays = signal<Holiday[]>([]);
  readonly departments = signal<Department[]>([]);
  readonly categories = signal<Category[]>([]);

  holidayName = '';
  holidayDate = '';
  deptName = '';
  catName = '';

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
    this.lookups.getSlaPolicies().subscribe({ next: (p) => this.policies.set(p) });
    this.lookups.getHolidays().subscribe({ next: (h) => this.holidays.set(h) });
    this.lookups.getDepartments().subscribe({ next: (d) => this.departments.set(d) });
    this.lookups.getCategories().subscribe({ next: (c) => this.categories.set(c) });
  }

  saveSla(p: SlaPolicy): void {
    this.lookups.updateSlaPolicy(p.id, {
      responseTimeMinutes: p.responseTimeMinutes,
      resolutionTimeMinutes: p.resolutionTimeMinutes,
      isActive: p.isActive
    }).subscribe({ next: () => this.loadAll() });
  }

  addHoliday(): void {
    if (!this.holidayName || !this.holidayDate) return;
    this.lookups.createHoliday({ name: this.holidayName, date: this.holidayDate, isRecurring: false }).subscribe({
      next: () => { this.holidayName = ''; this.holidayDate = ''; this.loadAll(); }
    });
  }

  removeHoliday(id: number): void {
    this.lookups.deleteHoliday(id).subscribe({ next: () => this.loadAll() });
  }

  addDepartment(): void {
    if (!this.deptName.trim()) return;
    this.lookups.saveDepartment({ name: this.deptName, isActive: true }).subscribe({
      next: () => { this.deptName = ''; this.loadAll(); }
    });
  }

  addCategory(): void {
    if (!this.catName.trim()) return;
    this.lookups.saveCategory({ name: this.catName, isActive: true }).subscribe({
      next: () => { this.catName = ''; this.loadAll(); }
    });
  }

  pLabel(priority: number): string { return PRIORITY_LABELS[priority] ?? ''; }
}
