import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import {
  AskAnswer,
  AuthSession,
  CreateDocumentPayload,
  DashboardSummary,
  DocumentComparison,
  DocumentDetail,
  DocumentListItem,
  SearchResult
} from '../models/galileoiq.models';

@Injectable({ providedIn: 'root' })
export class GalileoIqApiService {
  private readonly baseUrl = '/api';

  constructor(private readonly http: HttpClient) {}

  login(email: string, password: string) {
    return this.http.post<AuthSession>(`${this.baseUrl}/auth/login`, { email, password });
  }

  session(token: string) {
    return this.http.get<AuthSession>(`${this.baseUrl}/auth/session`, {
      headers: this.authHeaders(token)
    });
  }

  dashboard(token: string) {
    return this.http.get<DashboardSummary>(`${this.baseUrl}/dashboard/summary`, {
      headers: this.authHeaders(token)
    });
  }

  listDocuments(token: string, query = '', category = '', status = '') {
    let params = new HttpParams();
    if (query.trim()) {
      params = params.set('query', query.trim());
    }
    if (category) {
      params = params.set('category', category);
    }
    if (status) {
      params = params.set('status', status);
    }

    return this.http.get<DocumentListItem[]>(`${this.baseUrl}/documents`, {
      headers: this.authHeaders(token),
      params
    });
  }

  getDocument(token: string, documentId: string) {
    return this.http.get<DocumentDetail>(`${this.baseUrl}/documents/${documentId}`, {
      headers: this.authHeaders(token)
    });
  }

  createDocument(token: string, payload: CreateDocumentPayload) {
    return this.http.post<DocumentDetail>(`${this.baseUrl}/documents`, payload, {
      headers: this.authHeaders(token)
    });
  }

  ask(token: string, documentId: string, question: string) {
    return this.http.post<AskAnswer>(
      `${this.baseUrl}/documents/${documentId}/ask`,
      { question },
      { headers: this.authHeaders(token) }
    );
  }

  compare(token: string, documentId: string, leftVersionId?: string, rightVersionId?: string) {
    let params = new HttpParams();
    if (leftVersionId) {
      params = params.set('leftVersionId', leftVersionId);
    }
    if (rightVersionId) {
      params = params.set('rightVersionId', rightVersionId);
    }

    return this.http.get<DocumentComparison>(`${this.baseUrl}/documents/${documentId}/compare`, {
      headers: this.authHeaders(token),
      params
    });
  }

  search(token: string, query: string) {
    const params = new HttpParams().set('query', query.trim());
    return this.http.get<SearchResult[]>(`${this.baseUrl}/search`, {
      headers: this.authHeaders(token),
      params
    });
  }

  private authHeaders(token: string) {
    return new HttpHeaders({
      Authorization: `Bearer ${token}`
    });
  }
}
