import { Component, Input, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription, interval } from 'rxjs';

@Component({
  selector: 'app-sla-countdown',
  standalone: true,
  imports: [CommonModule],
  template: `
    <span class="sla-chip" [class]="statusClass()">
      {{ displayText() }}
    </span>
  `,
  styles: [`
    .sla-chip {
      display: inline-flex;
      align-items: center;
      padding: 3px 10px;
      border-radius: 999px;
      font-size: 0.78rem;
      font-weight: 600;
    }
    .sla-ok { background: #dcfce7; color: #166534; }
    .sla-warn { background: #fef3c7; color: #92400e; }
    .sla-breached { background: #fee2e2; color: #991b1b; }
    .sla-paused { background: #e2e8f0; color: #475569; }
  `]
})
export class SlaCountdownComponent implements OnInit, OnDestroy {
  @Input() deadlineUtc?: string;
  @Input() isBreached = false;
  @Input() isPaused = false;
  @Input() isCompleted = false;

  readonly displayText = signal('N/A');
  readonly statusClass = signal('sla-ok');
  private sub?: Subscription;

  ngOnInit(): void {
    this.update();
    this.sub = interval(15000).subscribe(() => this.update());
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  private update(): void {
    if (this.isCompleted) {
      this.displayText.set(this.isBreached ? 'Breached' : 'Met SLA');
      this.statusClass.set(this.isBreached ? 'sla-breached' : 'sla-ok');
      return;
    }
    if (this.isPaused) {
      this.displayText.set('Paused');
      this.statusClass.set('sla-paused');
      return;
    }
    if (!this.deadlineUtc) {
      this.displayText.set('No SLA');
      this.statusClass.set('sla-paused');
      return;
    }

    const diffMs = new Date(this.deadlineUtc).getTime() - Date.now();
    if (this.isBreached || diffMs <= 0) {
      this.displayText.set('SLA Breached');
      this.statusClass.set('sla-breached');
      return;
    }

    const totalMins = Math.floor(diffMs / 60000);
    const hours = Math.floor(totalMins / 60);
    const mins = totalMins % 60;
    this.displayText.set(hours > 0 ? `${hours}h ${mins}m left` : `${mins}m left`);
    this.statusClass.set(totalMins <= 60 ? 'sla-warn' : 'sla-ok');
  }
}
