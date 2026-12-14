import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import {
  AiApiService,
  KbApiService,
  LookupApiService,
  TicketApiService
} from '../../core/services/api.services';
import {
  AiClassifyResponse,
  AiTicketDraft,
  Category,
  Department,
  DuplicateSuggestion,
  KnowledgeArticle,
  SubCategory,
  TicketPriority
} from '../../core/models/models';

@Component({
  selector: 'app-create-ticket',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule,
    MatCardModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatButtonModule, MatIconModule
  ],
  template: `
    <div class="page-container">
      <div class="page-header"><h1>Create Support Ticket</h1></div>

      <div class="create-layout">
        <mat-card class="form-card">
          <mat-card-content>
            @if (error()) { <div class="alert-error">{{ error() }}</div> }

            <form [formGroup]="form" (ngSubmit)="submit()">
              <mat-form-field appearance="outline" class="full-width">
                <mat-label>Title</mat-label>
                <input matInput formControlName="title" placeholder="Short summary of the incident">
              </mat-form-field>

              <mat-form-field appearance="outline" class="full-width">
                <mat-label>Description</mat-label>
                <textarea matInput rows="5" formControlName="description" placeholder="Include error messages, steps, and impact"></textarea>
              </mat-form-field>

              <div class="flex-row mb-16">
                <button mat-stroked-button type="button" color="accent" (click)="runAiClassify()" [disabled]="aiLoading()">
                  <mat-icon>auto_awesome</mat-icon>
                  {{ aiLoading() ? 'Analyzing...' : 'AI Suggest Category & Priority' }}
                </button>
                <button mat-stroked-button type="button" (click)="checkDuplicates()">
                  <mat-icon>content_copy</mat-icon> Check Similar Tickets
                </button>
              </div>

              <div class="grid-two">
                <mat-form-field appearance="outline">
                  <mat-label>Category</mat-label>
                  <mat-select formControlName="categoryId" (selectionChange)="onCategoryChange()">
                    @for (c of categories(); track c.id) {
                      <mat-option [value]="c.id">{{ c.name }}</mat-option>
                    }
                  </mat-select>
                </mat-form-field>

                <mat-form-field appearance="outline">
                  <mat-label>Sub-Category</mat-label>
                  <mat-select formControlName="subCategoryId">
                    <mat-option [value]="null">None</mat-option>
                    @for (s of subCategories(); track s.id) {
                      <mat-option [value]="s.id">{{ s.name }}</mat-option>
                    }
                  </mat-select>
                </mat-form-field>

                <mat-form-field appearance="outline">
                  <mat-label>Priority</mat-label>
                  <mat-select formControlName="priority">
                    <mat-option [value]="0">Low</mat-option>
                    <mat-option [value]="1">Medium</mat-option>
                    <mat-option [value]="2">High</mat-option>
                    <mat-option [value]="3">Critical</mat-option>
                  </mat-select>
                </mat-form-field>

                <mat-form-field appearance="outline">
                  <mat-label>Department</mat-label>
                  <mat-select formControlName="departmentId">
                    @for (d of departments(); track d.id) {
                      <mat-option [value]="d.id">{{ d.name }}</mat-option>
                    }
                  </mat-select>
                </mat-form-field>
              </div>

              <div class="mb-16">
                <label class="file-label">Attachment (optional: png, jpg, pdf, txt, log, docx — max 5 MB)</label>
                <input type="file" (change)="onFileSelected($event)">
              </div>

              <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid || submitting()">
                {{ submitting() ? 'Submitting...' : 'Submit Ticket' }}
              </button>
            </form>
          </mat-card-content>
        </mat-card>

        <div class="side-panels">
          @if (aiSuggestion()) {
            <mat-card class="mb-16">
              <mat-card-header>
                <mat-card-title>AI Triage Suggestion ({{ aiSuggestion()!.provider }})</mat-card-title>
              </mat-card-header>
              <mat-card-content>
                <p><strong>Category:</strong> {{ aiSuggestion()!.suggestedCategoryName }}</p>
                <p><strong>Priority:</strong> {{ priorityName(aiSuggestion()!.suggestedPriority) }} ({{ aiSuggestion()!.confidence * 100 | number:'1.0-0' }}%)</p>
                <ul>
                  @for (tip of aiSuggestion()!.troubleshootingTips; track tip) {
                    <li>{{ tip }}</li>
                  }
                </ul>
                <button mat-stroked-button color="primary" (click)="applyAiSuggestion()">Apply Suggestion</button>
              </mat-card-content>
            </mat-card>
          }

          @if (kbSuggestions().length > 0) {
            <mat-card class="mb-16">
              <mat-card-header><mat-card-title>Suggested Knowledge Articles</mat-card-title></mat-card-header>
              <mat-card-content>
                @for (kb of kbSuggestions(); track kb.id) {
                  <div class="kb-item">
                    <strong>{{ kb.title }}</strong>
                    <p>{{ kb.content.slice(0, 140) }}...</p>
                  </div>
                }
              </mat-card-content>
            </mat-card>
          }

          @if (duplicates().length > 0) {
            <mat-card>
              <mat-card-header><mat-card-title>Possible Duplicate Tickets</mat-card-title></mat-card-header>
              <mat-card-content>
                @for (dup of duplicates(); track dup.ticketId) {
                  <div class="dup-item">
                    <strong>{{ dup.ticketNumber }}</strong>: {{ dup.title }} ({{ dup.similarityScore * 100 | number:'1.0-0' }}% match)
                  </div>
                }
              </mat-card-content>
            </mat-card>
          }
        </div>
      </div>
    </div>
  `,
  styles: [`
    .create-layout { display: grid; grid-template-columns: 2fr 1fr; gap: 20px; align-items: start; }
    @media (max-width: 960px) { .create-layout { grid-template-columns: 1fr; } }
    .grid-two { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
    .alert-error { background: #fee2e2; color: #991b1b; padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; }
    .file-label { display: block; font-size: 0.85rem; color: #475569; margin-bottom: 6px; }
    .kb-item, .dup-item { border-bottom: 1px solid #e2e8f0; padding: 8px 0; font-size: 0.88rem; }
  `]
})
export class CreateTicketComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly lookups = inject(LookupApiService);
  private readonly tickets = inject(TicketApiService);
  private readonly kb = inject(KbApiService);
  private readonly ai = inject(AiApiService);
  private readonly router = inject(Router);

  readonly categories = signal<Category[]>([]);
  readonly subCategories = signal<SubCategory[]>([]);
  readonly departments = signal<Department[]>([]);
  readonly kbSuggestions = signal<KnowledgeArticle[]>([]);
  readonly aiSuggestion = signal<AiClassifyResponse | null>(null);
  readonly duplicates = signal<DuplicateSuggestion[]>([]);
  readonly submitting = signal(false);
  readonly aiLoading = signal(false);
  readonly error = signal('');
  file: File | null = null;

  readonly form = this.fb.group({
    title: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(200)]],
    description: ['', [Validators.required, Validators.minLength(10)]],
    categoryId: [null as number | null, [Validators.required]],
    subCategoryId: [null as number | null],
    priority: [TicketPriority.Medium, [Validators.required]],
    departmentId: [null as number | null]
  });

  ngOnInit(): void {
    const aiDraft = window.history.state?.aiDraft as AiTicketDraft | undefined;
    this.lookups.getCategories().subscribe({
      next: (cats) => {
        this.categories.set(cats);
        if (aiDraft) {
          this.applyAiDraft(aiDraft);
        } else if (cats.length > 0) {
          this.form.patchValue({ categoryId: cats[0].id });
          this.onCategoryChange();
        }
      }
    });
    this.lookups.getDepartments().subscribe({ next: (d) => this.departments.set(d) });

    this.form.controls.description.valueChanges.pipe(
      debounceTime(500),
      distinctUntilChanged()
    ).subscribe((desc) => {
      const text = `${this.form.value.title ?? ''} ${desc ?? ''}`.trim();
      if (text.length >= 8) {
        this.kb.suggest(text).subscribe({ next: (res) => this.kbSuggestions.set(res) });
      }
    });
  }

  private applyAiDraft(draft: AiTicketDraft): void {
    this.form.patchValue({
      title: draft.title,
      description: draft.description,
      categoryId: draft.categoryId,
      subCategoryId: draft.subCategoryId ?? null,
      priority: draft.priority
    });
    this.onCategoryChange();
    if (draft.subCategoryId) {
      this.form.patchValue({ subCategoryId: draft.subCategoryId });
    }
  }

  onCategoryChange(): void {
    const cat = this.categories().find((c) => c.id === this.form.value.categoryId);
    this.subCategories.set(cat?.subCategories ?? []);
    this.form.patchValue({ subCategoryId: null });
  }

  runAiClassify(): void {
    const desc = this.form.value.description ?? '';
    if (desc.trim().length < 5) return;
    this.aiLoading.set(true);
    this.ai.classify(this.form.value.title ?? '', desc).subscribe({
      next: (res) => {
        this.aiLoading.set(false);
        this.aiSuggestion.set(res);
      },
      error: () => this.aiLoading.set(false)
    });
  }

  applyAiSuggestion(): void {
    const s = this.aiSuggestion();
    if (!s) return;
    this.form.patchValue({
      categoryId: s.suggestedCategoryId ?? this.form.value.categoryId,
      priority: s.suggestedPriority
    });
    this.onCategoryChange();
    if (s.suggestedSubCategoryId) {
      this.form.patchValue({ subCategoryId: s.suggestedSubCategoryId });
    }
  }

  checkDuplicates(): void {
    const v = this.form.getRawValue();
    if (!v.categoryId || !v.title) return;
    this.tickets.checkDuplicates(v.categoryId, v.departmentId, v.title, v.description ?? '').subscribe({
      next: (res) => this.duplicates.set(res)
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.file = input.files?.[0] ?? null;
  }

  submit(): void {
    if (this.form.invalid) return;
    this.submitting.set(true);
    this.error.set('');

    const v = this.form.getRawValue();
    this.tickets.create({
      title: v.title!,
      description: v.description!,
      priority: v.priority!,
      categoryId: v.categoryId!,
      subCategoryId: v.subCategoryId,
      departmentId: v.departmentId
    }).subscribe({
      next: (ticket) => {
        if (this.file) {
          this.tickets.uploadAttachment(ticket.id, this.file).subscribe({
            next: () => this.router.navigate(['/tickets', ticket.id]),
            error: () => this.router.navigate(['/tickets', ticket.id])
          });
        } else {
          this.router.navigate(['/tickets', ticket.id]);
        }
      },
      error: (err) => {
        this.submitting.set(false);
        this.error.set(err?.error?.detail || 'Failed to create ticket.');
      }
    });
  }

  priorityName(p: TicketPriority): string {
    return ['Low', 'Medium', 'High', 'Critical'][p] ?? 'Medium';
  }
}
