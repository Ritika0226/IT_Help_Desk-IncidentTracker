import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { LookupApiService, UserApiService } from '../../core/services/api.services';
import { AuthService } from '../../core/services/auth.service';
import { Category, Department, UserSummary } from '../../core/models/models';

@Component({
  selector: 'app-user-management',
  standalone: true,
  imports: [CommonModule, FormsModule, MatCardModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  template: `
    <div class="page-container">
      <div class="page-header"><h1>User & Skill Management</h1></div>

      @if (error()) { <div class="alert-error">{{ error() }}</div> }

      @if (canManage()) {
        <mat-card class="mb-16">
          <mat-card-header><mat-card-title>Create User</mat-card-title></mat-card-header>
          <mat-card-content>
            <div class="form-grid">
              <mat-form-field appearance="outline"><mat-label>Full Name</mat-label><input matInput [(ngModel)]="newUser.fullName"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Email</mat-label><input matInput [(ngModel)]="newUser.email"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Employee ID</mat-label><input matInput [(ngModel)]="newUser.employeeId"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Password (min 10 chars)</mat-label><input matInput type="password" [(ngModel)]="newUser.password"></mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Department</mat-label>
                <mat-select [(ngModel)]="newUser.departmentId">
                  @for (d of departments(); track d.id) { <mat-option [value]="d.id">{{ d.name }}</mat-option> }
                </mat-select>
              </mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Role</mat-label>
                <mat-select [(ngModel)]="newUser.role">
                  @for (r of allowedCreateRoles(); track r) { <mat-option [value]="r">{{ r }}</mat-option> }
                </mat-select>
              </mat-form-field>
            </div>
            <button mat-flat-button color="primary" (click)="createUser()">Create User</button>
          </mat-card-content>
        </mat-card>
      }

      <mat-card>
        <mat-card-content>
          <table mat-table [dataSource]="users()" class="full-width">
            <ng-container matColumnDef="fullName">
              <th mat-header-cell *matHeaderCellDef>Name</th>
              <td mat-cell *matCellDef="let u">{{ u.fullName }}</td>
            </ng-container>
            <ng-container matColumnDef="email">
              <th mat-header-cell *matHeaderCellDef>Email</th>
              <td mat-cell *matCellDef="let u">{{ u.email }}</td>
            </ng-container>
            <ng-container matColumnDef="roles">
              <th mat-header-cell *matHeaderCellDef>Role</th>
              <td mat-cell *matCellDef="let u">{{ u.roles.join(', ') }}</td>
            </ng-container>
            <ng-container matColumnDef="department">
              <th mat-header-cell *matHeaderCellDef>Department</th>
              <td mat-cell *matCellDef="let u">{{ u.departmentName || '-' }}</td>
            </ng-container>
            <ng-container matColumnDef="status">
              <th mat-header-cell *matHeaderCellDef>Status</th>
              <td mat-cell *matCellDef="let u">{{ u.isActive ? 'Active' : 'Inactive' }}</td>
            </ng-container>
            <ng-container matColumnDef="actions">
              <th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let u">
                @if (canManage()) {
                  <button mat-button color="warn" (click)="toggleActive(u)">
                    {{ u.isActive ? 'Deactivate' : 'Activate' }}
                  </button>
                  @if (u.roles.includes('SupportAgent')) {
                    <button mat-button color="primary" (click)="selectAgentForSkills(u)">Skills</button>
                  }
                }
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="cols"></tr>
            <tr mat-row *matRowDef="let row; columns: cols;"></tr>
          </table>
        </mat-card-content>
      </mat-card>

      @if (editingSkillsUser()) {
        <mat-card class="mt-16">
          <mat-card-header><mat-card-title>Assign Skills for {{ editingSkillsUser()!.fullName }}</mat-card-title></mat-card-header>
          <mat-card-content>
            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Categories</mat-label>
              <mat-select multiple [(ngModel)]="selectedSkillIds">
                @for (c of categories(); track c.id) {
                  <mat-option [value]="c.id">{{ c.name }}</mat-option>
                }
              </mat-select>
            </mat-form-field>
            <button mat-flat-button color="primary" (click)="saveSkills()">Save Skills</button>
          </mat-card-content>
        </mat-card>
      }
    </div>
  `,
  styles: [`
    .form-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 12px; }
    .alert-error { background: #fee2e2; color: #991b1b; padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; }
  `]
})
export class UserManagementComponent implements OnInit {
  private readonly userApi = inject(UserApiService);
  private readonly lookups = inject(LookupApiService);
  private readonly auth = inject(AuthService);

  readonly users = signal<UserSummary[]>([]);
  readonly departments = signal<Department[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly editingSkillsUser = signal<UserSummary | null>(null);
  readonly error = signal('');

  selectedSkillIds: number[] = [];
  cols = ['fullName', 'email', 'roles', 'department', 'status', 'actions'];

  newUser = {
    fullName: '',
    email: '',
    employeeId: '',
    password: '',
    departmentId: null as number | null,
    role: 'Employee'
  };

  ngOnInit(): void {
    this.loadUsers();
    this.lookups.getDepartments().subscribe({ next: (d) => this.departments.set(d) });
    this.lookups.getCategories().subscribe({ next: (c) => this.categories.set(c) });
  }

  canManage(): boolean {
    return this.auth.hasAnyRole(['SuperAdmin', 'ITAdmin']);
  }

  allowedCreateRoles(): string[] {
    if (this.auth.hasAnyRole(['SuperAdmin'])) return ['ITAdmin'];
    return ['SupportManager', 'SupportAgent', 'Employee'];
  }

  loadUsers(): void {
    this.userApi.list({ pageSize: 100 }).subscribe({ next: (r) => this.users.set(r.items) });
  }

  createUser(): void {
    this.error.set('');
    this.userApi.create(this.newUser).subscribe({
      next: () => {
        this.newUser = { fullName: '', email: '', employeeId: '', password: '', departmentId: null, role: this.allowedCreateRoles()[0] };
        this.loadUsers();
      },
      error: (e) => this.error.set(e?.error?.detail || 'Failed to create user.')
    });
  }

  toggleActive(u: UserSummary): void {
    this.userApi.setActive(u.id, !u.isActive).subscribe({ next: () => this.loadUsers() });
  }

  selectAgentForSkills(u: UserSummary): void {
    this.editingSkillsUser.set(u);
    this.userApi.getById(u.id).subscribe({
      next: (detail) => { this.selectedSkillIds = detail.skills.map((s) => s.categoryId); }
    });
  }

  saveSkills(): void {
    const u = this.editingSkillsUser();
    if (!u) return;
    this.userApi.updateSkills(u.id, this.selectedSkillIds).subscribe({
      next: () => {
        this.editingSkillsUser.set(null);
        this.loadUsers();
      }
    });
  }
}
