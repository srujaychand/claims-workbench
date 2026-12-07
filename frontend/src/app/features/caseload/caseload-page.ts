import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';
import { PageHeader } from '../../shared/components/page-header/page-header';

/** Caseload: placeholder until step 9 adds the list, summary counts and filters. */
@Component({
  selector: 'pv-caseload-page',
  imports: [PageHeader],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<pv-page-header [title]="title()" subtitle="The claim list arrives in the next step." />`,
})
export class CaseloadPage {
  private readonly auth = inject(AuthService);
  protected readonly title = computed(() => (this.auth.isSupervisor() ? 'All claims' : 'My caseload'));
}
