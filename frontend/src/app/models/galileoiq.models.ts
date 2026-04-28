export interface AuthSession {
  id: string;
  fullName: string;
  email: string;
  department: string;
  accentColor: string;
  role: string;
  token: string;
}

export interface DashboardSummary {
  totalDocuments: number;
  highRiskDocuments: number;
  expiringWithin30Days: number;
  compareReadyDocuments: number;
  needsReviewDocuments: number;
  riskDistribution: RiskDistribution[];
  categoryBreakdown: CategoryBreakdown[];
  recentDocuments: RecentDocument[];
}

export interface RiskDistribution {
  severity: string;
  count: number;
}

export interface CategoryBreakdown {
  category: string;
  count: number;
}

export interface RecentDocument {
  id: string;
  title: string;
  category: string;
  status: string;
  summary: string;
  uploadedAtUtc: string;
  expirationDateUtc?: string | null;
}

export interface DocumentListItem {
  id: string;
  title: string;
  category: string;
  counterparty: string;
  status: string;
  summary: string;
  tags: string[];
  ownerName: string;
  uploadedAtUtc: string;
  effectiveDateUtc?: string | null;
  expirationDateUtc?: string | null;
  versionCount: number;
  highRiskCount: number;
}

export interface DocumentDetail extends DocumentListItem {
  currentVersionId: string;
  versions: DocumentVersion[];
  extractedFields: ExtractedField[];
  riskFlags: RiskFlag[];
  sourceText: string;
}

export interface DocumentVersion {
  id: string;
  versionNumber: number;
  uploadedAtUtc: string;
  summary: string;
}

export interface ExtractedField {
  fieldName: string;
  fieldValue: string;
  confidenceScore: number;
  sourceSnippet: string;
}

export interface RiskFlag {
  severity: string;
  type: string;
  message: string;
  sourceSnippet: string;
}

export interface CreateDocumentPayload {
  title: string;
  category: string;
  counterparty: string;
  tags: string[];
  effectiveDateUtc?: string | null;
  expirationDateUtc?: string | null;
  sourceText: string;
}

export interface AskAnswer {
  answer: string;
  citations: Citation[];
}

export interface Citation {
  versionId: string;
  label: string;
  snippet: string;
}

export interface SearchResult {
  documentId: string;
  versionId: string;
  title: string;
  category: string;
  counterparty: string;
  score: number;
  snippet: string;
}

export interface DocumentComparison {
  documentId: string;
  title: string;
  leftVersion: DocumentVersion;
  rightVersion: DocumentVersion;
  overview: string;
  changes: ComparisonChange[];
}

export interface ComparisonChange {
  changeType: string;
  content: string;
}
