import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { tr } from './i18n/tr';
import { AlternativesTable } from './ui/alternatives-table';
import { BoxesEditor } from './ui/boxes-editor';
import { ItemsEditor } from './ui/items-editor';
import { ResultSummary } from './ui/result-summary';
import { RuleEditor } from './ui/rule-editor';
import { PackScene } from './ui/scene/pack-scene';
import { ThemeService } from './ui/theme.service';

@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ResultSummary, PackScene, AlternativesTable, ItemsEditor, BoxesEditor, RuleEditor],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  protected readonly t = tr;
  protected readonly theme = inject(ThemeService);
}
