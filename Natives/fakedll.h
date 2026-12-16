// This header resembles the ones we got from company
#pragma once

// Only include this header once per c++ file
#include <windows.h>

struct DbItem
{
    char name[32];
    int price;
    int id;
};

enum UserRole
{
    RoleAdmin = 1,
    RoleUser = 2,
    RoleGuest = 3
};

// Returns a pointer to three items owned by the DLL.
extern "C" const DbItem* APIENTRY GetDataFromDb();

extern "C" int APIENTRY GetDataCount();

// Returns TRUE for correct credentials and set UserId. userId will be 0 on failure.
extern "C" BOOL APIENTRY AuthenticateUser(const char* username, const char* password, int* userId); 