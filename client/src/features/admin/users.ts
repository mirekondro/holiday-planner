import type { UserDto } from '../../api/generated/Api.ts'

export function findAccountant(users: UserDto[]): UserDto | undefined {
  return users.find((u) => u.role === 'Accountant')
}
