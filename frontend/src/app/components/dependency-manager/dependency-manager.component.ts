import { Component, inject, signal, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TopologyStore } from '../../state/topology.store';
import {
  CreateServiceRequest,
  CreateEndpointRequest,
  CreateDependencyRequest,
  EnvironmentType,
  CommunicationType,
  DependencyStatus
} from '../../core/models/topology.models';

@Component({
  selector: 'app-dependency-manager',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './dependency-manager.component.html',
  styleUrls: ['./dependency-manager.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DependencyManagerComponent {
  readonly store = inject(TopologyStore);

  readonly activeTab = signal<'service' | 'dependency'>('service');
  readonly submissionSuccess = signal<string | null>(null);
  readonly submissionError = signal<string | null>(null);

  // Form State: Register Service
  readonly serviceName = signal<string>('');
  readonly serviceDescription = signal<string>('');
  readonly serviceOwnerTeam = signal<string>('');
  readonly serviceLanguage = signal<string>('');
  readonly serviceEnvironment = signal<EnvironmentType>('Prod');
  readonly endpoints = signal<CreateEndpointRequest[]>([
    { path: '/api/v1/health', httpMethod: 'GET', schemaDefinition: '{"status":"string"}' }
  ]);

  // Form State: Connect Dependency
  readonly sourceServiceId = signal<string>('');
  readonly targetServiceId = signal<string>('');
  readonly commType = signal<CommunicationType>('REST');
  readonly depStatus = signal<DependencyStatus>('Active');

  addEndpointRow(): void {
    this.endpoints.update(list => [
      ...list,
      { path: '/api/v1/', httpMethod: 'GET', schemaDefinition: '' }
    ]);
  }

  removeEndpointRow(index: number): void {
    this.endpoints.update(list => list.filter((_, i) => i !== index));
  }

  updateEndpoint(index: number, field: keyof CreateEndpointRequest, value: string): void {
    this.endpoints.update(list => {
      const copy = [...list];
      copy[index] = { ...copy[index], [field]: value };
      return copy;
    });
  }

  async submitRegisterService(): Promise<void> {
    this.submissionError.set(null);
    this.submissionSuccess.set(null);

    if (!this.serviceName().trim() || !this.serviceOwnerTeam().trim()) {
      this.submissionError.set('Service name and owner team are required.');
      return;
    }

    const payload: CreateServiceRequest = {
      name: this.serviceName().trim(),
      description: this.serviceDescription().trim(),
      ownerTeam: this.serviceOwnerTeam().trim(),
      languageOrFramework: this.serviceLanguage().trim() || '.NET 10 / C# 14',
      environment: this.serviceEnvironment(),
      endpoints: this.endpoints().filter(e => e.path.trim().length > 0)
    };

    try {
      const result = await this.store.registerService(payload);
      this.submissionSuccess.set(`Successfully registered service '${result.name}'.`);
      this.resetServiceForm();
    } catch (err: unknown) {
      this.submissionError.set(err instanceof Error ? err.message : 'Failed to register service.');
    }
  }

  async submitConnectDependency(): Promise<void> {
    this.submissionError.set(null);
    this.submissionSuccess.set(null);

    const source = this.sourceServiceId();
    const target = this.targetServiceId();

    if (!source || !target) {
      this.submissionError.set('Please select both a Source and Target microservice.');
      return;
    }

    if (source === target) {
      this.submissionError.set('A microservice cannot have a dependency on itself.');
      return;
    }

    const payload: CreateDependencyRequest = {
      sourceServiceId: source,
      targetServiceId: target,
      communicationType: this.commType(),
      status: this.depStatus()
    };

    try {
      await this.store.connectDependency(payload);
      this.submissionSuccess.set('Successfully connected microservice dependency.');
    } catch (err: unknown) {
      this.submissionError.set(err instanceof Error ? err.message : 'Failed to connect dependency.');
    }
  }

  private resetServiceForm(): void {
    this.serviceName.set('');
    this.serviceDescription.set('');
    this.serviceOwnerTeam.set('');
    this.serviceLanguage.set('');
    this.serviceEnvironment.set('Prod');
    this.endpoints.set([{ path: '/api/v1/health', httpMethod: 'GET', schemaDefinition: '{"status":"string"}' }]);
  }
}
