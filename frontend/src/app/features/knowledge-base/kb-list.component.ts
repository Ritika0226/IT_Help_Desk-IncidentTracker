import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatIconModule } from '@angular/material/icon';
import { KbApiService, LookupApiService } from '../../core/services/api.services';
import { AuthService } from '../../core/services/auth.service';
import { Category, KnowledgeArticle } from '../../core/models/models';

@Component({
  selector: 'app-kb-list',
  standalone: true,
  imports: [CommonModule, FormsModule, MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule, MatIconModule],
  template: `
    <div class="page-container">
      <div class="page-header"><h1>Knowledge Base</h1></div>

      <mat-card class="mb-16">
        <mat-card-content>
          <div class="flex-row">
            <mat-form-field appearance="outline" class="grow">
              <mat-label>Search articles</mat-label>
              <input matInput [(ngModel)]="searchTerm" (keyup.enter)="load()" placeholder="VPN, password, Outlook...">
            </mat-form-field>
            <mat-form-field appearance="outline">
              <mat-label>Category</mat-label>
              <mat-select [(ngModel)]="categoryId" (selectionChange)="load()">
                <mat-option [value]="undefined">All Categories</mat-option>
                @for (c of categories(); track c.id) { <mat-option [value]="c.id">{{ c.name }}</mat-option> }
              </mat-select>
            </mat-form-field>
            <button mat-flat-button color="primary" (click)="load()">Search</button>
          </div>
        </mat-card-content>
      </mat-card>

      @if (canEdit()) {
        <mat-card class="mb-16">
          <mat-card-header><mat-card-title>Publish New Article</mat-card-title></mat-card-header>
          <mat-card-content>
            <div class="flex-row">
              <mat-form-field appearance="outline" class="grow"><mat-label>Title</mat-label><input matInput [(ngModel)]="newTitle"></mat-form-field>
              <mat-form-field appearance="outline"><mat-label>Keywords</mat-label><input matInput [(ngModel)]="newKeywords"></mat-form-field>
              <mat-form-field appearance="outline">
                <mat-label>Category</mat-label>
                <mat-select [(ngModel)]="newCategoryId">
                  <mat-option [value]="null">General</mat-option>
                  @for (c of categories(); track c.id) { <mat-option [value]="c.id">{{ c.name }}</mat-option> }
                </mat-select>
              </mat-form-field>
            </div>
            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Content</mat-label>
              <textarea matInput rows="3" [(ngModel)]="newContent"></textarea>
            </mat-form-field>
            <button mat-flat-button color="primary" (click)="createArticle()">Publish</button>
          </mat-card-content>
        </mat-card>
      }

      @for (a of articles(); track a.id) {
        <mat-card class="mb-16">
          <mat-card-header>
            <mat-card-title>{{ a.title }}</mat-card-title>
            <mat-card-subtitle>{{ a.categoryName || 'General' }} • Keywords: {{ a.keywords }}</mat-card-subtitle>
          </mat-card-header>
          <mat-card-content>
            <p class="article-body">{{ a.content }}</p>
            <div class="flex-row">
              <button mat-stroked-button color="primary" (click)="vote(a.id, true)">
                <mat-icon>thumb_up</mat-icon> Helpful ({{ a.helpfulCount }})
              </button>
              <button mat-stroked-button (click)="vote(a.id, false)">
                <mat-icon>thumb_down</mat-icon> Not Helpful ({{ a.notHelpfulCount }})
              </button>
            </div>
          </mat-card-content>
        </mat-card>
      }
    </div>
  `,
  styles: [`.grow { flex: 1; } .article-body { white-space: pre-wrap; margin-bottom: 12px; }`]
})
export class KbListComponent implements OnInit {
  private readonly kb = inject(KbApiService);
  private readonly lookups = inject(LookupApiService);
  private readonly auth = inject(AuthService);

  readonly articles = signal<KnowledgeArticle[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly canEdit = computed(() => this.auth.hasAnyRole(['SuperAdmin', 'ITAdmin', 'SupportManager']));

  searchTerm = '';
  categoryId: number | undefined;
  newTitle = '';
  newKeywords = '';
  newContent = '';
  newCategoryId: number | null = null;

  ngOnInit(): void {
    this.load();
    this.lookups.getCategories().subscribe({ next: (c) => this.categories.set(c) });
  }

  load(): void {
    this.kb.search(this.searchTerm || undefined, this.categoryId).subscribe({
      next: (r) => this.articles.set(r)
    });
  }

  createArticle(): void {
    if (!this.newTitle || !this.newContent) return;
    this.kb.create({
      title: this.newTitle,
      keywords: this.newKeywords,
      content: this.newContent,
      categoryId: this.newCategoryId,
      isPublished: true
    }).subscribe({
      next: () => {
        this.newTitle = '';
        this.newKeywords = '';
        this.newContent = '';
        this.load();
      }
    });
  }

  vote(id: number, helpful: boolean): void {
    this.kb.feedback(id, helpful).subscribe({ next: () => this.load() });
  }
}
