import {
  AfterViewChecked,
  Component,
  ElementRef,
  OnInit,
  ViewChild,
  computed,
  inject,
  signal
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import {
  AiChatMessage,
  AiChatResponse,
  AiTicketDraft,
  PRIORITY_LABELS,
  TicketPriority
} from '../../core/models/models';
import { AiApiService } from '../../core/services/api.services';

@Component({
  selector: 'app-ai-assistant',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatChipsModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule
  ],
  template: `
    <div class="assistant-page">
      <header class="assistant-header">
        <div>
          <span class="eyebrow"><mat-icon>auto_awesome</mat-icon> ResolveX AI assistant</span>
          <h1>Tell us what is not working</h1>
          <p>I will ask one focused question at a time and guide you through safe checks.</p>
        </div>
        <button mat-stroked-button type="button" routerLink="/employee/create">
          <mat-icon>confirmation_number</mat-icon>
          Manual ticket
        </button>
      </header>

      <div class="assistant-layout">
        <mat-card class="chat-card">
          <div class="chat-topbar">
            <div class="ai-avatar"><mat-icon>smart_toy</mat-icon></div>
            <div>
              <strong>ResolveX Assistant</strong>
              <span><i></i> Ready to help</span>
            </div>
          </div>

          <div class="messages" #messagesContainer>
            @for (message of messages(); track $index) {
              <div class="message-row" [class.employee]="message.role === 'employee'">
                @if (message.role === 'assistant') {
                  <div class="mini-avatar"><mat-icon>smart_toy</mat-icon></div>
                }
                <div class="bubble">
                  {{ message.content }}
                </div>
              </div>
            }

            @if (typing()) {
              <div class="message-row">
                <div class="mini-avatar"><mat-icon>smart_toy</mat-icon></div>
                <div class="typing" aria-label="Assistant is typing">
                  <span></span><span></span><span></span>
                </div>
              </div>
            }
          </div>

          @if (suggestedQuestions().length > 0 && !typing()) {
            <div class="suggestions">
              <span>Suggested answers</span>
              <mat-chip-set>
                @for (question of suggestedQuestions(); track question) {
                  <mat-chip (click)="sendQuick(question)">{{ question }}</mat-chip>
                }
              </mat-chip-set>
            </div>
          }

          @if (steps().length > 0) {
            <section class="steps-card">
              <div class="section-title">
                <mat-icon>checklist</mat-icon>
                <div>
                  <strong>Troubleshooting steps</strong>
                  <span>Try these in order. Stop if a step feels unsafe.</span>
                </div>
              </div>
              <ol>
                @for (step of steps(); track step; let i = $index) {
                  <li><span>{{ i + 1 }}</span>{{ step }}</li>
                }
              </ol>
              <div class="resolution-actions">
                <button mat-flat-button class="fixed-button" (click)="markResolved()">
                  <mat-icon>check_circle</mat-icon>
                  This fixed my issue
                </button>
                <button mat-stroked-button (click)="stillNeedHelp()">
                  <mat-icon>support_agent</mat-icon>
                  Still need help
                </button>
              </div>
            </section>
          }

          @if (error()) {
            <div class="assistant-error" role="alert">
              <mat-icon>error_outline</mat-icon>
              <span>{{ error() }}</span>
            </div>
          }

          <form class="composer" (ngSubmit)="sendMessage()">
            <mat-form-field appearance="outline">
              <mat-label>Describe your issue</mat-label>
              <textarea
                matInput
                rows="2"
                [(ngModel)]="input"
                name="message"
                [disabled]="typing()"
                placeholder="Example: My VPN disconnects every few minutes..."
              ></textarea>
            </mat-form-field>
            <button
              mat-flat-button
              class="send-button"
              type="submit"
              [disabled]="typing() || !input.trim()"
              aria-label="Send message">
              <mat-icon>send</mat-icon>
            </button>
          </form>
        </mat-card>

        <aside class="insight-panel">
          <mat-card class="summary-card">
            <div class="panel-heading">
              <div>
                <span>Live issue summary</span>
                <h2>{{ draft() ? 'Ticket preview' : 'What we know' }}</h2>
              </div>
              <mat-icon>{{ draft() ? 'description' : 'psychology' }}</mat-icon>
            </div>

            @if (probableCause()) {
              <div class="summary-block">
                <span>Probable cause</span>
                <p>{{ probableCause() }}</p>
              </div>
            }

            @if (draft()) {
              <div class="draft-preview">
                <span class="priority" [class]="priorityClass(draft()!.priority)">
                  {{ priorityLabel(draft()!.priority) }} priority
                </span>
                <h3>{{ draft()!.title }}</h3>
                <p>{{ draft()!.description }}</p>
                <div class="draft-meta">
                  <span><mat-icon>category</mat-icon>{{ draft()!.categoryName }}</span>
                  @if (draft()!.subCategoryName) {
                    <span><mat-icon>subdirectory_arrow_right</mat-icon>{{ draft()!.subCategoryName }}</span>
                  }
                </div>
                <button mat-flat-button class="create-ticket-button" (click)="createTicket()">
                  <mat-icon>add_circle</mat-icon>
                  Create support ticket
                </button>
                <small>You can edit every field before submitting.</small>
              </div>
            } @else {
              <div class="empty-summary">
                <mat-icon>chat_bubble_outline</mat-icon>
                <p>Start by describing the issue. Your probable cause and ticket summary will appear here.</p>
              </div>
            }
          </mat-card>

          @if (resolved()) {
            <mat-card class="resolved-card">
              <mat-icon>task_alt</mat-icon>
              <div>
                <strong>Issue resolved</strong>
                <p>No support ticket was created.</p>
              </div>
            </mat-card>
          }
        </aside>
      </div>
    </div>
  `,
  styleUrl: './ai-assistant.component.scss'
})
export class AiAssistantComponent implements OnInit, AfterViewChecked {
  @ViewChild('messagesContainer') messagesContainer?: ElementRef<HTMLDivElement>;

  private readonly ai = inject(AiApiService);
  private readonly router = inject(Router);

  readonly messages = signal<AiChatMessage[]>([]);
  readonly suggestedQuestions = signal<string[]>([
    'My internet/VPN is not working',
    'My password or login is blocked',
    'An application keeps crashing',
    'A device or peripheral is failing'
  ]);
  readonly steps = signal<string[]>([]);
  readonly probableCause = signal('');
  readonly draft = signal<AiTicketDraft | null>(null);
  readonly typing = signal(false);
  readonly resolved = signal(false);
  readonly error = signal('');

  input = '';
  private shouldScroll = false;

  readonly canPrepare = computed(() =>
    this.messages().some((message) => message.role === 'employee')
  );

  ngOnInit(): void {
    this.messages.set([
      {
        role: 'assistant',
        content: 'Hi — describe the IT problem you are facing. I will help identify the likely cause and safe troubleshooting steps.'
      }
    ]);
  }

  ngAfterViewChecked(): void {
    if (this.shouldScroll) {
      this.scrollToBottom();
      this.shouldScroll = false;
    }
  }

  sendQuick(question: string): void {
    this.input = question;
    this.sendMessage();
  }

  sendMessage(): void {
    const message = this.input.trim();
    if (!message || this.typing()) {
      return;
    }

    const history = this.messages().map((item) => ({ ...item }));
    this.messages.update((items) => [...items, { role: 'employee', content: message }]);
    this.input = '';
    this.error.set('');
    this.typing.set(true);
    this.suggestedQuestions.set([]);
    this.shouldScroll = true;

    this.ai.chat(message, history).subscribe({
      next: (response) => {
        this.applyResponse(response);
        this.typing.set(false);
        this.shouldScroll = true;
      },
      error: () => {
        this.typing.set(false);
        this.applyLocalFallback(message);
      }
    });
  }

  markResolved(): void {
    const history = this.messages().map((item) => ({ ...item }));
    this.typing.set(true);
    this.ai.feedback(history, true, this.probableCause()).subscribe({
      next: (response) => {
        this.applyResponse(response);
        this.resolved.set(true);
        this.draft.set(null);
        this.typing.set(false);
      },
      error: () => {
        this.typing.set(false);
        this.resolved.set(true);
      }
    });
  }

  stillNeedHelp(): void {
    const history = this.messages().map((item) => ({ ...item }));
    this.typing.set(true);
    this.error.set('');
    this.ai.feedback(history, false, this.probableCause()).subscribe({
      next: () => {
        this.ai.prepareTicket(history, this.probableCause()).subscribe({
          next: (draft) => {
            this.draft.set(draft);
            this.typing.set(false);
            this.messages.update((items) => [
              ...items,
              {
                role: 'assistant',
                content: 'I prepared a support ticket draft. Review it on the right, then edit it before submitting.'
              }
            ]);
            this.shouldScroll = true;
          },
          error: () => {
            this.typing.set(false);
            this.error.set('Could not prepare the ticket. Please use manual ticket creation.');
          }
        });
      },
      error: () => {
        this.typing.set(false);
        this.error.set('Could not prepare the ticket. Please use manual ticket creation.');
      }
    });
  }

  createTicket(): void {
    const draft = this.draft();
    if (!draft) {
      return;
    }

    this.router.navigate(['/employee/create'], {
      state: { aiDraft: draft }
    });
  }

  priorityLabel(priority: TicketPriority): string {
    return PRIORITY_LABELS[priority] ?? 'Medium';
  }

  priorityClass(priority: TicketPriority): string {
    return `priority-${this.priorityLabel(priority).toLowerCase()}`;
  }

  private applyResponse(response: AiChatResponse): void {
    this.messages.update((items) => [
      ...items,
      { role: 'assistant', content: response.message }
    ]);

    if (response.followUpQuestion) {
      this.messages.update((items) => [
        ...items,
        { role: 'assistant', content: response.followUpQuestion! }
      ]);
    }

    this.suggestedQuestions.set(response.suggestedQuestions ?? []);
    this.steps.set(response.troubleshootingSteps ?? []);
    this.probableCause.set(response.probableCause ?? '');
    if (response.ticketDraft) {
      this.draft.set(response.ticketDraft);
    }
  }

  private applyLocalFallback(message: string): void {
    const normalized = message.toLowerCase();
    const isNetwork = normalized.includes('internet') ||
      normalized.includes('vpn') ||
      normalized.includes('wifi') ||
      normalized.includes('network');

    this.messages.update((items) => [
      ...items,
      {
        role: 'assistant',
        content: isNetwork
          ? 'The backend AI service is unavailable, so I switched to safe offline troubleshooting.'
          : 'The backend AI service is unavailable, so I switched to a safe manual troubleshooting fallback.'
      }
    ]);

    this.steps.set(isNetwork
      ? [
          'Restart your device and reconnect to the corporate network.',
          'Check whether other websites or internal tools are reachable.',
          'Reconnect the VPN and note the exact error shown.'
        ]
      : [
          'Restart the affected application or device.',
          'Check for pending updates and capture the exact error.',
          'Retry once after closing unrelated programs.'
        ]);
    this.probableCause.set(isNetwork
      ? 'Network connectivity or VPN configuration may be affected.'
      : 'Application configuration or a recent update may be causing the issue.');
    this.suggestedQuestions.set(['This fixed my issue', 'Still need help']);
    this.error.set('');
  }

  private scrollToBottom(): void {
    const element = this.messagesContainer?.nativeElement;
    if (element) {
      element.scrollTop = element.scrollHeight;
    }
  }
}
