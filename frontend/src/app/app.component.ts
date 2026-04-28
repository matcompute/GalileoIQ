import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize, forkJoin } from 'rxjs';
import {
  AskAnswer,
  AuthSession,
  CreateDocumentPayload,
  DashboardSummary,
  DocumentComparison,
  DocumentDetail,
  DocumentListItem,
  SearchResult
} from './models/galileoiq.models';
import { GalileoIqApiService } from './services/galileoiq-api.service';

@Component({
  selector: 'app-root',
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent implements OnInit {
  protected readonly documentCategories = ['', 'Contract', 'Invoice', 'Policy', 'Procurement', 'Compliance'];
  protected readonly documentStatuses = ['', 'Ready', 'NeedsReview', 'Processing'];
  protected readonly demoAccounts = [
    { label: 'Admin', email: 'admin@galileoiq.io', role: 'Admin' },
    { label: 'Operations', email: 'ops.manager@galileoiq.io', role: 'Operations Manager' },
    { label: 'Analyst', email: 'analyst@galileoiq.io', role: 'Analyst' },
    { label: 'Executive', email: 'executive@galileoiq.io', role: 'Executive Viewer' }
  ];

  protected readonly session = signal<AuthSession | null>(null);
  protected readonly dashboard = signal<DashboardSummary | null>(null);
  protected readonly documents = signal<DocumentListItem[]>([]);
  protected readonly selectedDocument = signal<DocumentDetail | null>(null);
  protected readonly comparison = signal<DocumentComparison | null>(null);
  protected readonly searchResults = signal<SearchResult[]>([]);
  protected readonly askAnswer = signal<AskAnswer | null>(null);
  protected readonly isLoading = signal(false);
  protected readonly isAuthenticating = signal(false);
  protected readonly isSearching = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly infoMessage = signal(
    'Use the seeded GalileoIQ workspace to review expiring agreements, compare versions, and ask grounded questions with citations.'
  );

  protected loginEmail = 'admin@galileoiq.io';
  protected loginPassword = 'GalileoIQ123!';
  protected libraryQuery = '';
  protected categoryFilter = '';
  protected statusFilter = '';
  protected semanticQuery = 'renewal notice window';
  protected question = 'What is the renewal notice period and are there liability concerns?';
  protected selectedComparisonLeftId = '';
  protected selectedComparisonRightId = '';

  protected ingestForm = {
    title: 'Tuscan Warehouse Automation Addendum',
    category: 'Contract',
    counterparty: 'Tuscan Distribution Group',
    tags: 'automation, warehouse, vendor',
    effectiveDate: '2026-05-01',
    expirationDate: '2026-09-30',
    sourceText:
      'Effective Date: 2026-05-01\nExpiration Date: 2026-09-30\nRenewal Notice: 45 days before expiration\nGoverning Law: Italy\nPayment Terms: net 30\nThe supplier will deliver scanning automation, handheld devices, and warehouse integration support across the Livorno and Lucca distribution network.'
  };

  protected readonly metricCards = computed(() => {
    const summary = this.dashboard();
    if (!summary) {
      return [];
    }

    return [
      { label: 'Documents', value: summary.totalDocuments, tone: 'blue' },
      { label: 'High risk', value: summary.highRiskDocuments, tone: 'gold' },
      { label: 'Expiring in 30 days', value: summary.expiringWithin30Days, tone: 'rose' },
      { label: 'Compare ready', value: summary.compareReadyDocuments, tone: 'mint' }
    ];
  });

  protected readonly selectedVersionOptions = computed(() => this.selectedDocument()?.versions ?? []);

  constructor(private readonly api: GalileoIqApiService) {}

  ngOnInit(): void {
    const storedToken = localStorage.getItem('galileoiq.token');
    if (storedToken) {
      this.restoreSession(storedToken);
    }
  }

  protected login(): void {
    this.clearMessages();
    this.isAuthenticating.set(true);

    this.api
      .login(this.loginEmail, this.loginPassword)
      .pipe(finalize(() => this.isAuthenticating.set(false)))
      .subscribe({
        next: (session) => {
          this.completeSession(session);
          this.infoMessage.set(`Signed in as ${session.fullName}.`);
          this.loadWorkspace();
        },
        error: () => {
          this.errorMessage.set('Login failed. Use the seeded GalileoIQ credentials and try again.');
        }
      });
  }

  protected logout(): void {
    localStorage.removeItem('galileoiq.token');
    this.session.set(null);
    this.dashboard.set(null);
    this.documents.set([]);
    this.selectedDocument.set(null);
    this.comparison.set(null);
    this.searchResults.set([]);
    this.askAnswer.set(null);
    this.infoMessage.set('Signed out. GalileoIQ is ready for another walkthrough.');
  }

  protected chooseDemo(email: string): void {
    this.loginEmail = email;
    this.loginPassword = 'GalileoIQ123!';
  }

  protected applyLibraryFilters(): void {
    this.loadWorkspace(this.selectedDocument()?.id);
  }

  protected openDocument(documentId: string): void {
    const token = this.session()?.token;
    if (!token) {
      return;
    }

    this.api.getDocument(token, documentId).subscribe({
      next: (document) => {
        this.selectedDocument.set(document);
        this.askAnswer.set(null);
        this.syncComparisonSelection(document);
      },
      error: () => {
        this.errorMessage.set('GalileoIQ could not load the selected document.');
      }
    });
  }

  protected runSemanticSearch(): void {
    const token = this.session()?.token;
    if (!token || !this.semanticQuery.trim()) {
      this.searchResults.set([]);
      return;
    }

    this.isSearching.set(true);

    this.api
      .search(token, this.semanticQuery)
      .pipe(finalize(() => this.isSearching.set(false)))
      .subscribe({
        next: (results) => this.searchResults.set(results),
        error: () => {
          this.errorMessage.set('Semantic search is not available right now.');
        }
      });
  }

  protected askSelected(): void {
    const token = this.session()?.token;
    const document = this.selectedDocument();

    if (!token || !document || !this.question.trim()) {
      return;
    }

    this.api.ask(token, document.id, this.question.trim()).subscribe({
      next: (answer) => {
        this.askAnswer.set(answer);
        this.infoMessage.set('GalileoIQ grounded the answer using document citations.');
      },
      error: () => {
        this.errorMessage.set('The answer could not be generated from the selected document.');
      }
    });
  }

  protected createDocument(): void {
    const token = this.session()?.token;
    if (!token) {
      return;
    }

    this.clearMessages();
    this.isLoading.set(true);

    const payload: CreateDocumentPayload = {
      title: this.ingestForm.title.trim(),
      category: this.ingestForm.category,
      counterparty: this.ingestForm.counterparty.trim(),
      tags: this.ingestForm.tags
        .split(',')
        .map((tag) => tag.trim())
        .filter(Boolean),
      effectiveDateUtc: this.toIsoDate(this.ingestForm.effectiveDate),
      expirationDateUtc: this.toIsoDate(this.ingestForm.expirationDate),
      sourceText: this.ingestForm.sourceText.trim()
    };

    this.api
      .createDocument(token, payload)
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: (document) => {
          this.infoMessage.set(`Created ${document.title} and analyzed the latest version.`);
          this.resetIngestForm();
          this.loadWorkspace(document.id);
          this.semanticQuery = document.counterparty;
          this.runSemanticSearch();
        },
        error: () => {
          this.errorMessage.set('GalileoIQ could not ingest the document. Check the text and try again.');
        }
      });
  }

  protected updateComparison(): void {
    const token = this.session()?.token;
    const document = this.selectedDocument();

    if (!token || !document || !this.selectedComparisonLeftId || !this.selectedComparisonRightId) {
      return;
    }

    this.api
      .compare(token, document.id, this.selectedComparisonLeftId, this.selectedComparisonRightId)
      .subscribe({
        next: (comparison) => this.comparison.set(comparison),
        error: () => {
          this.comparison.set(null);
        }
      });
  }

  protected formatDate(value?: string | null): string {
    if (!value) {
      return 'N/A';
    }

    return new Intl.DateTimeFormat('en-GB', {
      day: '2-digit',
      month: 'short',
      year: 'numeric'
    }).format(new Date(value));
  }

  protected formatDateTime(value: string): string {
    return new Intl.DateTimeFormat('en-GB', {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    }).format(new Date(value));
  }

  protected formatConfidence(value: number): string {
    return `${Math.round(value * 100)}%`;
  }

  protected isExpiringSoon(item: DocumentListItem | DocumentDetail): boolean {
    if (!item.expirationDateUtc) {
      return false;
    }

    const expiry = new Date(item.expirationDateUtc).getTime();
    return expiry - Date.now() <= 1000 * 60 * 60 * 24 * 30;
  }

  protected trackByDocument(_index: number, document: DocumentListItem): string {
    return document.id;
  }

  private restoreSession(token: string): void {
    this.api.session(token).subscribe({
      next: (session) => {
        this.completeSession(session);
        this.loadWorkspace();
      },
      error: () => {
        localStorage.removeItem('galileoiq.token');
      }
    });
  }

  private completeSession(session: AuthSession): void {
    this.session.set(session);
    localStorage.setItem('galileoiq.token', session.token);
  }

  private loadWorkspace(selectedDocumentId?: string): void {
    const token = this.session()?.token;
    if (!token) {
      return;
    }

    this.isLoading.set(true);
    this.clearMessages(false);

    forkJoin({
      dashboard: this.api.dashboard(token),
      documents: this.api.listDocuments(token, this.libraryQuery, this.categoryFilter, this.statusFilter)
    })
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: ({ dashboard, documents }) => {
          this.dashboard.set(dashboard);
          this.documents.set(documents);

          const nextDocumentId = selectedDocumentId ?? this.selectedDocument()?.id ?? documents[0]?.id;
          if (nextDocumentId) {
            this.openDocument(nextDocumentId);
          } else {
            this.selectedDocument.set(null);
            this.comparison.set(null);
          }

          if (this.semanticQuery.trim()) {
            this.runSemanticSearch();
          }
        },
        error: () => {
          this.errorMessage.set('GalileoIQ could not load the workspace right now.');
        }
      });
  }

  private syncComparisonSelection(document: DocumentDetail): void {
    if (document.versions.length < 2) {
      this.selectedComparisonLeftId = '';
      this.selectedComparisonRightId = '';
      this.comparison.set(null);
      return;
    }

    this.selectedComparisonRightId = document.versions[0].id;
    this.selectedComparisonLeftId = document.versions[1].id;
    this.updateComparison();
  }

  private resetIngestForm(): void {
    this.ingestForm = {
      title: '',
      category: 'Contract',
      counterparty: '',
      tags: 'renewal, vendor',
      effectiveDate: '',
      expirationDate: '',
      sourceText: ''
    };
  }

  private toIsoDate(value: string): string | null {
    return value ? `${value}T00:00:00Z` : null;
  }

  private clearMessages(clearInfo = true): void {
    this.errorMessage.set('');
    if (clearInfo) {
      this.infoMessage.set('');
    }
  }
}
